using System;
using System.Threading;

namespace Friflo.Engine.ECS.ReadyCode;

internal sealed class ReaderWriterLockMgr(ReaderWriterLockSlim rwLock) : IDisposable
{
    private enum LockTypes
    {
        None,
        Read,
        Write,
        Upgradeable
    }

    private LockTypes enteredLockType = LockTypes.None;

    internal void EnterReadLock()
    {
        rwLock.EnterReadLock();
        enteredLockType = LockTypes.Read;
    }

    internal void EnterWriteLock()
    {
        // Only query loops take the read lock. Held by this thread, it means a structural change from
        // inside a loop on this store: report it as such, not as the LockRecursionException
        // EnterWriteLock would throw. CurrentReadCount first: IsReadLockHeld is a thread-local lookup.
        if (rwLock.CurrentReadCount > 0 && rwLock.IsReadLockHeld) {
            throw EntityStoreBase.StructuralChangeWithinQueryLoop();
        }
        rwLock.EnterWriteLock();
        enteredLockType = LockTypes.Write;
    }

    internal void EnterUpgradeableReadLock()
    {
        rwLock.EnterUpgradeableReadLock();
        enteredLockType = LockTypes.Upgradeable;
    }

    private void ExitLock()
    {
        switch (enteredLockType)
        {
            case LockTypes.Read:
                rwLock.ExitReadLock();
                enteredLockType = LockTypes.None;
                return;
            case LockTypes.Write:
                rwLock.ExitWriteLock();
                enteredLockType = LockTypes.None;
                return;
            case LockTypes.Upgradeable:
                rwLock.ExitUpgradeableReadLock();
                enteredLockType = LockTypes.None;
                return;
        }
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        ExitLock();
    }

    ~ReaderWriterLockMgr()
    {
        ExitLock();
    }
}