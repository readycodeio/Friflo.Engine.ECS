using System;
using System.Runtime.CompilerServices;
using System.Threading;
using Friflo.Engine.ECS.ReadyCode;

namespace Friflo.Engine.ECS;

public partial class EntityStoreBase
{
    internal readonly ReaderWriterLockSlim RwLock = new(LockRecursionPolicy.SupportsRecursion);
    
    internal ReaderWriterLockMgr GetScopedLock() => new(RwLock);

    /// <summary>
    /// Mark a loop over this store as open, for code outside Friflo that holds references or pointers into
    /// archetype chunk memory while it runs. Until the matching <see cref="ExitQueryLoop"/> every structural
    /// change to the store throws a <see cref="StructuralChangeException"/>, as inside a query loop:
    /// create, delete or clone an entity, add or remove a component, tag or relation, apply a batch, play
    /// back a command buffer, or grow an archetype's capacity.<br/>
    /// Calls nest. Prefer <see cref="OpenQueryLoop"/>, which closes the loop on dispose.
    /// </summary>
    /// <remarks>
    /// Does not take the store's lock. A structural change from another thread while the loop is open
    /// throws as well, but it is not prevented: the check is not synchronized with the change.
    /// </remarks>
    public void EnterQueryLoop() {
        Interlocked.Increment(ref internBase.activeQueryLoops);
    }

    /// <summary>Close a loop opened with <see cref="EnterQueryLoop"/>.</summary>
    /// <remarks>
    /// The counter is shared with Friflo's own query loops. An unmatched call while one of them is open is not
    /// detected: it closes that loop's count instead, and structural changes inside that loop no longer throw.
    /// </remarks>
    /// <exception cref="InvalidOperationException">No loop is open on the store.</exception>
    public void ExitQueryLoop() {
        if (Interlocked.Decrement(ref internBase.activeQueryLoops) >= 0) {
            return;
        }
        Interlocked.Increment(ref internBase.activeQueryLoops);
        throw new InvalidOperationException($"{nameof(ExitQueryLoop)}() without an open query loop");
    }

    /// <summary>
    /// Open a loop with <see cref="EnterQueryLoop"/> and return a scope that closes it on dispose:
    /// <c>using var loop = store.OpenQueryLoop();</c>
    /// </summary>
    public QueryLoopScope OpenQueryLoop() {
        EnterQueryLoop();
        return new QueryLoopScope(this);
    }

    /// <summary>Throws if a query loop is open on the store. See: structural change choke points in <see cref="Archetype"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ThrowIfInQueryLoop() {
        if (internBase.activeQueryLoops > 0) {
            throw StructuralChangeWithinQueryLoop();
        }
    }
}