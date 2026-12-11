using System.Collections.Generic;
using Friflo.Engine.ECS;
using NUnit.Framework;
using static NUnit.Framework.Assert;
// ReSharper disable ParameterOnlyUsedForPreconditionCheck.Local

// ReSharper disable ConditionalTernaryEqualBranch
// ReSharper disable CompareOfFloatsByEqualityOperator
// ReSharper disable StringLiteralTypo
// ReSharper disable InconsistentNaming
namespace Tests.ECS.Arch {

public static class Test_Query_ForEach
{
    [Test]
    public static void Test_Query_ForEach_Revision()
    {
        var store   = new EntityStore();
        for (int i = 0; i < 10; i++) {
            var e = store.CreateEntity(new Position(), new Rotation(), new Scale3(), new MyComponent1(), new MyComponent2());
            e.DeleteEntity();
        }
        var entity = store.CreateEntity(new Position(), new Rotation(), new Scale3(), new MyComponent1(), new MyComponent2());
        AreEqual(10, entity.Revision);
        {
            var query = store.Query<Position, Rotation, Scale3, MyComponent1, MyComponent2>();
            query.ForEachEntity((ref Position _, ref Rotation _, ref Scale3 _, ref MyComponent1 _, ref MyComponent2 _, Entity e) => {
                IsTrue(entity == e);    // check id & revision
            });
        }
        {
            var query = store.Query<Position, Rotation, Scale3, MyComponent1>();
            query.ForEachEntity((ref Position _, ref Rotation _, ref Scale3 _, ref MyComponent1 _, Entity e) => {
                IsTrue(entity == e);    // check id & revision
            });
        }
        {
            var query = store.Query<Position, Rotation, Scale3>();
            query.ForEachEntity((ref Position _, ref Rotation _, ref Scale3 _, Entity e) => {
                IsTrue(entity == e);    // check id & revision
            });
        }
        {
            var query = store.Query<Position, Rotation>();
            query.ForEachEntity((ref Position _, ref Rotation _, Entity e) => {
                IsTrue(entity == e);    // check id & revision
            });
        }
        {
            var query = store.Query<Position>();
            query.ForEachEntity((ref Position _, Entity e) => {
                IsTrue(entity == e);    // check id & revision
            });
        }
    }
    
    [Test]
    public static void Test_Query_ForEach_Entity_Perf()
    {
        var count = 5; // 5_000_000
        var store   = new EntityStore();
        for (int n = 1; n <= 1000; n++) {
            store.CreateEntity(new Position());
        }
        var query = store.Query<Position>();
        for (int n = 1; n <= count; n++) {
            query.ForEachEntity(static (ref Position position, Entity entity) => {
                position.x++;
            });
        }
    }
    
    [Test]
    public static void Test_Query_ForEach_Chunks_Perf()
    {
        var count = 5; // 5_000_000
        var store   = new EntityStore();
        for (int n = 1; n <= 1000; n++) {
            store.CreateEntity(new Position());
        }
        var query = store.Query<Position>();
        for (int n = 1; n <= count; n++) {
            foreach (var (positions, entities) in query.Chunks) {
                var chunkSpan = positions.Span;
                for (int i = 0; i < chunkSpan.Length; i++) {
                    chunkSpan[i].x++;                    
                }
            }
        }
    }
    
    private sealed class ContextLog
    {
        internal readonly List<(int id, int tag)> Calls = new();
    }
    
    [Test]
    public static void Test_Query_ForEachEntity_Context_1_Component()
    {
        var store   = new EntityStore();
        var ids     = new List<int>();
        for (int n = 0; n < 5; n++) {
            ids.Add(store.CreateEntity(new Position()).Id);
        }
        var log     = new ContextLog();
        var query   = store.Query<Position>();
        query.ForEachEntity(static (ref Position position, Entity entity, ContextLog context) => {
            position.x = 7;
            context.Calls.Add((entity.Id, 11));
        }, log);
        AreEqual(5, log.Calls.Count);
        for (int n = 0; n < 5; n++) {
            AreEqual((ids[n], 11), log.Calls[n]);
            AreEqual(7, store.GetEntityById(ids[n]).GetComponent<Position>().x);
        }
    }
    
    [Test]
    public static void Test_Query_ForEachEntity_Context_2_Components()
    {
        var store   = new EntityStore();
        var ids     = new List<int>();
        for (int n = 0; n < 5; n++) {
            ids.Add(store.CreateEntity(new Position(), new MyComponent2()).Id);
        }
        var log     = new ContextLog();
        var query   = store.Query<Position, MyComponent2>();
        query.ForEachEntity(static (ref Position position, ref MyComponent2 component, Entity entity, ContextLog context) => {
            component.b = 3;
            context.Calls.Add((entity.Id, 22));
        }, log);
        AreEqual(5, log.Calls.Count);
        for (int n = 0; n < 5; n++) {
            AreEqual((ids[n], 22), log.Calls[n]);
            AreEqual(3, store.GetEntityById(ids[n]).GetComponent<MyComponent2>().b);
        }
    }
    
    [Test]
    public static void Test_Query_ForEachEntity_Context_static_lambda_with_this_as_context()
    {
        var store   = new EntityStore();
        store.CreateEntity(new Position());
        store.CreateEntity(new Position());
        var holder  = new ContextHolder();
        holder.Run(store);
        AreEqual(2, holder.Count);
    }
    
    private sealed class ContextHolder
    {
        internal int Count;
        
        internal void Run(EntityStore store)
        {
            store.Query<Position>().ForEachEntity(static (ref Position _, Entity _, ContextHolder self) => {
                self.Count++;
            }, this);
        }
    }
}

}

