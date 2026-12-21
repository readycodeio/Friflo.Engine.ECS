using System;
using Friflo.Engine.ECS;
using Friflo.Engine.ECS.Serialize;
using NUnit.Framework;
using Tests.ECS.Index;
using Tests.ECS.Relations;
using AttackRelation = Tests.ECS.Relations.AttackRelation;

// ReSharper disable InconsistentNaming
namespace Tests.ECS.Arch {

/// <summary>
/// Every structural change throws a <see cref="StructuralChangeException"/> while a loop over the store is open:
/// one of Friflo's query loops, or a loop marked with <see cref="EntityStoreBase.OpenQueryLoop"/>.
/// </summary>
public static class Test_StructuralChangeGuard
{
    /// <summary>A store with one entity, so a <c>Query&lt;Position&gt;</c> loop runs exactly once.</summary>
    private static EntityStore CreateStore() {
        var store = new EntityStore();
        store.CreateEntity(new Position());
        return store;
    }

    /// <summary>
    /// <paramref name="change"/> throws inside a Friflo query loop and inside an <see cref="EntityStoreBase.OpenQueryLoop"/>
    /// scope, leaves the entity count unchanged (and passes <paramref name="unchanged"/>), and succeeds once both are closed.
    /// </summary>
    private static void AssertGuarded(EntityStoreBase store, Action change, Action unchanged = null)
    {
        var count = store.Count;
        int loops = 0;
        foreach (var _ in store.Query<Position>().Chunks) {
            loops++;
            Assert.Throws<StructuralChangeException>(() => change());
            unchanged?.Invoke();
        }
        Assert.AreEqual(1, loops);
        Assert.AreEqual(count, store.Count);
        {
            using var loop = store.OpenQueryLoop();
            Assert.Throws<StructuralChangeException>(() => change());
            unchanged?.Invoke();
        }
        Assert.AreEqual(count, store.Count);
        change();
    }

    // --- create
    [Test]
    public static void Test_StructuralChangeGuard_CreateEntity() {
        var store = CreateStore();
        AssertGuarded(store, () => store.CreateEntity());
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CreateEntity_id() {
        var store = CreateStore();
        AssertGuarded(store, () => store.CreateEntity(100));
        Assert.IsFalse(store.GetEntityById(100).IsNull);
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CreateEntity_components() {
        var store = CreateStore();
        AssertGuarded(store, () => store.CreateEntity(new Position(), new Rotation()));
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_Archetype_CreateEntity() {
        var store       = CreateStore();
        var archetype   = store.GetArchetype(ComponentTypes.Get<Rotation>());
        AssertGuarded(store, () => archetype.CreateEntity());
        Assert.AreEqual(1, archetype.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_Archetype_CreateEntities() {
        var store       = CreateStore();
        var archetype   = store.GetArchetype(ComponentTypes.Get<Rotation>());
        AssertGuarded(store, () => archetype.CreateEntities(10));
        Assert.AreEqual(10, archetype.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CreateEntityBatch() {
        var store = CreateStore();
        AssertGuarded(store, () => store.Batch().Add(new Rotation()).CreateEntity());
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CloneEntity() {
        var store   = CreateStore();
        var source  = store.CreateEntity(new Rotation());
        AssertGuarded(store, () => store.CloneEntity(source));
        Assert.AreEqual(3, store.Count);
    }

    // --- delete
    [Test]
    public static void Test_StructuralChangeGuard_DeleteEntity() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(new Rotation());
        AssertGuarded(store, () => entity.DeleteEntity());
        Assert.IsTrue(entity.IsNull);
        Assert.AreEqual(1, store.Count);
    }

    // --- components
    [Test]
    public static void Test_StructuralChangeGuard_AddComponent() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => entity.AddComponent(new Rotation()));
        Assert.IsTrue(entity.HasComponent<Rotation>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_RemoveComponent() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(new Rotation());
        AssertGuarded(store, () => entity.RemoveComponent<Rotation>());
        Assert.IsFalse(entity.HasComponent<Rotation>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_Add_components() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => entity.Add(new Rotation(), new Scale3()));
        Assert.IsTrue(entity.HasComponent<Scale3>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_Remove_components() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(new Rotation(), new Scale3());
        AssertGuarded(store, () => entity.Remove<Rotation, Scale3>());
        Assert.IsFalse(entity.HasComponent<Scale3>());
    }

    // --- tags
    [Test]
    public static void Test_StructuralChangeGuard_AddTag() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => entity.AddTag<TestTag>());
        Assert.IsTrue(entity.Tags.Has<TestTag>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_RemoveTag() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(Tags.Get<TestTag>());
        AssertGuarded(store, () => entity.RemoveTag<TestTag>());
        Assert.IsFalse(entity.Tags.Has<TestTag>());
    }

    // --- batch, command buffer, copy, data entity
    [Test]
    public static void Test_StructuralChangeGuard_EntityBatch() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => new EntityBatch().Add(new Rotation()).ApplyTo(entity));
        Assert.IsTrue(entity.HasComponent<Rotation>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_CommandBuffer_Playback() {
        var store   = CreateStore();
        var buffer  = store.GetCommandBuffer();
        buffer.CreateEntity();
        AssertGuarded(store, () => buffer.Playback());
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_CopyEntity() {
        var store   = CreateStore();
        var source  = store.CreateEntity(new Rotation());
        var target  = store.CreateEntity();
        AssertGuarded(store, () => EntityStore.CopyEntity(source, target));
        Assert.IsTrue(target.HasComponent<Rotation>());
    }

    [Test]
    public static void Test_StructuralChangeGuard_DataEntityToEntity() {
        var store       = CreateStore();
        var converter   = EntityConverter.Default;
        AssertGuarded(store, () => converter.DataEntityToEntity(new DataEntity { pid = 100 }, store, out _));
        Assert.AreEqual(2, store.Count);
    }

    // --- relations
    [Test]
    public static void Test_StructuralChangeGuard_AddRelation() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        AssertGuarded(store, () => entity.AddRelation(new IntRelation { value = 1 }), () => {
            Assert.AreEqual(0, entity.GetRelations<IntRelation>().Length);
            Assert.AreEqual(0, EntityUtils.GetRelationTypes(entity).Count); // the owner flag is set only after AddEntity()
        });
        Assert.AreEqual(1, entity.GetRelations<IntRelation>().Length);
        Assert.AreEqual(1, EntityUtils.GetRelationTypes(entity).Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_RemoveRelation() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        entity.AddRelation(new IntRelation { value = 1 });
        entity.AddRelation(new IntRelation { value = 2 });
        AssertGuarded(store, () => entity.RemoveRelation<IntRelation, int>(1),
            () => Assert.AreEqual(2, entity.GetRelations<IntRelation>().Length));
        Assert.AreEqual(1, entity.GetRelations<IntRelation>().Length);
        Assert.AreEqual(2, entity.GetRelation<IntRelation, int>(2).value);
    }

    // --- capacity
    [Test]
    public static void Test_StructuralChangeGuard_EnsureCapacity() {
        var store       = CreateStore();
        var archetype   = store.GetArchetype(ComponentTypes.Get<Rotation>());
        var capacity    = archetype.Capacity;
        AssertGuarded(store, () => archetype.EnsureCapacity(capacity + 1));
        Assert.Greater(archetype.Capacity, capacity);

        // not structural: the capacity is already there
        using var loop = store.OpenQueryLoop();
        archetype.EnsureCapacity(1);
    }

    // --- RawEntityStore
    [Test]
    public static void Test_StructuralChangeGuard_RawEntityStore() {
        var store       = new RawEntityStore();
        var archetype   = store.GetArchetype(ComponentTypes.Get<Position>());
        var id          = store.CreateEntity(archetype);
        int created     = 0;
        AssertGuarded(store, () => created = store.CreateEntity(archetype));
        Assert.AreEqual(id + 1, created); // no id taken by a create that threw
        AssertGuarded(store, () => created = store.CreateEntity());
        Assert.AreEqual(id + 2, created);
        AssertGuarded(store, () => store.DeleteEntity(id));
        Assert.AreEqual(2, store.Count);
    }

    /// <summary>A create that throws does not take an id: with RecycleIds on, the next create gets the recycled one.</summary>
    [Test]
    public static void Test_StructuralChangeGuard_ids_not_lost() {
        var store       = CreateStore();
        store.RecycleIds = true;
        var source      = store.CreateEntity(new Rotation());
        var archetype   = store.GetArchetype(ComponentTypes.Get<Rotation>());
        Func<Entity>[] creates = {
            () => store.CreateEntity(),
            () => store.CloneEntity(source),
            () => archetype.CreateEntity(),
            () => store.Batch().Add(new Rotation()).CreateEntity(),
            () => store.CreateEntity(Tags.Get<TestTag>()),
            () => store.CreateEntity(new Scale3()),
        };
        foreach (var create in creates) {
            var recycled    = store.CreateEntity();
            var id          = recycled.Id;
            recycled.DeleteEntity(); // id goes to the recycle stack
            Entity created  = default;
            AssertGuarded(store, () => created = create());
            Assert.AreEqual(id, created.Id);
            created.DeleteEntity();
        }
    }
    
    // --- other routes
    [Test]
    public static void Test_StructuralChangeGuard_store_Entities() {
        var store   = CreateStore();
        var other   = store.CreateEntity(new Rotation());
        int loops   = 0;
        foreach (var entity in store.Entities) {
            loops++;
            Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
            Assert.Throws<StructuralChangeException>(() => other.DeleteEntity());
            Assert.Throws<StructuralChangeException>(() => entity.AddComponent(new Scale3()));
            Assert.Throws<StructuralChangeException>(() => entity.AddTag<TestTag>());
        }
        Assert.AreEqual(2, loops);
        Assert.AreEqual(2, store.Count);
        other.DeleteEntity();
    }
    
    [Test]
    public static void Test_StructuralChangeGuard_AddChild() {
        var store   = CreateStore();
        var parent  = store.CreateEntity(); // no TreeNode yet: adding a child adds it
        var child   = store.CreateEntity();
        AssertGuarded(store, () => parent.AddChild(child), () => Assert.AreEqual(0, parent.ChildCount));
        Assert.AreEqual(parent.Id, child.Parent.Id);
    }
    
    /// <summary>Moving a child to a parent without TreeNode throws before it leaves its old parent.</summary>
    [Test]
    public static void Test_StructuralChangeGuard_AddChild_reparent() {
        var store       = CreateStore();
        var oldParent   = store.CreateEntity();
        var child       = store.CreateEntity();
        oldParent.AddChild(child);
        var newParent   = store.CreateEntity();
        int events      = 0;
        store.OnChildEntitiesChanged += _ => events++;
        AssertGuarded(store, () => newParent.AddChild(child), () => {
            Assert.AreEqual(oldParent.Id, child.Parent.Id);
            Assert.AreEqual(1, oldParent.ChildCount);
            Assert.AreEqual(0, newParent.ChildCount);
            Assert.AreEqual(0, events);
        });
        Assert.AreEqual(newParent.Id, child.Parent.Id);
        Assert.AreEqual(0, oldParent.ChildCount);
        Assert.AreEqual(2, events); // remove + add
    }
    
    [Test]
    public static void Test_StructuralChangeGuard_EntityList() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        var list    = new EntityList(store);
        list.Add(entity);
        AssertGuarded(store, () => list.ApplyAddTags(Tags.Get<TestTag>()));
        Assert.IsTrue(entity.Tags.Has<TestTag>());
        AssertGuarded(store, () => list.ApplyBatch(new EntityBatch().Add(new Rotation())));
        Assert.IsTrue(entity.HasComponent<Rotation>());
    }
    
    [Test]
    public static void Test_StructuralChangeGuard_link_relation() {
        var store   = CreateStore();
        var entity  = store.CreateEntity();
        var target  = store.CreateEntity();
        AssertGuarded(store, () => entity.AddRelation(new AttackRelation { target = target }),
            () => Assert.AreEqual(0, target.GetIncomingLinks<AttackRelation>().Count));
        Assert.AreEqual(1, target.GetIncomingLinks<AttackRelation>().Count);
        AssertGuarded(store, () => entity.RemoveRelation<AttackRelation, Entity>(target),
            () => Assert.AreEqual(1, target.GetIncomingLinks<AttackRelation>().Count));
        Assert.AreEqual(0, target.GetIncomingLinks<AttackRelation>().Count);
    }
    
    /// <summary>Copying from another store into a target that changes archetype throws before its indexes change.</summary>
    [Test]
    public static void Test_StructuralChangeGuard_CopyEntity_other_store() {
        var sourceStore = new EntityStore();
        var source      = sourceStore.CreateEntity(new Rotation());
        var store       = CreateStore();
        var target      = store.CreateEntity(new IndexedInt { value = 7 });
        AssertGuarded(store, () => EntityStore.CopyEntity(source, target),
            () => Assert.AreEqual(1, store.GetEntitiesWithComponentValue<IndexedInt, int>(7).Count));
        Assert.AreEqual(0, store.GetEntitiesWithComponentValue<IndexedInt, int>(7).Count);
        Assert.IsTrue(target.HasComponent<Rotation>());
    }
    
    // --- scope behaviour
    [Test]
    public static void Test_StructuralChangeGuard_scope_closed() {
        var store = CreateStore();
        {
            using var loop = store.OpenQueryLoop();
        }
        store.CreateEntity().AddComponent(new Rotation());
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_nested_scopes() {
        var store = CreateStore();
        using (store.OpenQueryLoop()) {
            using (store.OpenQueryLoop()) {
                Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
            }
            // outer scope still open
            Assert.Throws<StructuralChangeException>(() => store.CreateEntity());

            // a Friflo loop nested in the scope, and a scope nested in the loop
            foreach (var _ in store.Query<Position>().Chunks) {
                using var inner = store.OpenQueryLoop();
                Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
            }
            Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
        }
        store.CreateEntity();
        Assert.AreEqual(2, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_method_pair() {
        var store = CreateStore();
        store.EnterQueryLoop();
        store.EnterQueryLoop();
        Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
        store.ExitQueryLoop();
        Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
        store.ExitQueryLoop();
        store.CreateEntity();

        var e = Assert.Throws<InvalidOperationException>(() => store.ExitQueryLoop());
        Assert.AreEqual("ExitQueryLoop() without an open query loop", e!.Message);
        // the failed exit left the counter at zero
        store.CreateEntity();
        Assert.AreEqual(3, store.Count);
    }

    [Test]
    public static void Test_StructuralChangeGuard_exception_in_scope() {
        var store = CreateStore();
        Assert.Throws<ArgumentException>(() => {
            using var loop = store.OpenQueryLoop();
            throw new ArgumentException("in scope");
        });
        // the scope closed on the way out: the counter is balanced
        store.CreateEntity();
        Assert.Throws<InvalidOperationException>(() => store.ExitQueryLoop());
    }

    [Test]
    public static void Test_StructuralChangeGuard_dispose_twice() {
        var store   = CreateStore();
        var loop    = store.OpenQueryLoop();
        loop.Dispose();
        loop.Dispose();
        default(QueryLoopScope).Dispose();
        store.CreateEntity();
        Assert.Throws<InvalidOperationException>(() => store.ExitQueryLoop());
    }

    /// <summary>A query with <see cref="ArchetypeQuery.ThrowOnStructuralChange"/> = false opts its own loops out, not a scope.</summary>
    [Test]
    public static void Test_StructuralChangeGuard_ThrowOnStructuralChange_false() {
        var store = CreateStore();
        var query = store.Query<Position>();
        query.ThrowOnStructuralChange = false;
        foreach (var _ in query.Chunks) {
            store.CreateEntity().DeleteEntity();
            using var loop = store.OpenQueryLoop();
            Assert.Throws<StructuralChangeException>(() => store.CreateEntity());
        }
        Assert.AreEqual(1, store.Count);
    }

    /// <summary>Reads, component writes and recording into a command buffer are not structural.</summary>
    [Test]
    public static void Test_StructuralChangeGuard_not_structural() {
        var store   = CreateStore();
        var entity  = store.CreateEntity(new Position());
        var buffer  = store.GetCommandBuffer();
        using var loop = store.OpenQueryLoop();
        entity.GetComponent<Position>().x = 42;
        Assert.AreEqual(42, entity.GetComponent<Position>().x);
        buffer.CreateEntity();
        buffer.DeleteEntity(entity.Id);
        Assert.AreEqual(2, store.Count);
    }
}

}
