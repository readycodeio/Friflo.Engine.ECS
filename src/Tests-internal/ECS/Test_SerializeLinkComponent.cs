using Friflo.Engine.ECS;
using Friflo.Engine.ECS.Serialize;
using Friflo.Engine.ECS.Utils;
using NUnit.Framework;
using Tests.ECS.Index;
using Tests.ECS.Serialize;
using static NUnit.Framework.Assert;


// ReSharper disable InconsistentNaming
namespace Internal.ECS {

public static class Test_SerializeLinkComponent
{
   
// Entity 1002 is loaded after the link that points to it.
private const string Json =
@"[{
    ""id"": 1,
    ""components"": {
        ""LinkComponent"": {""entity"":1002}
    }
},{
    ""id"": 1002
}]";


    [Test]
    public static void Test_SerializeEntity_read_present()
    {
        var store       = new EntityStore();
        var serializer  = new EntitySerializer();
        var stream      = Test_Serializer.StringAsStream(Json);
        
        var result = serializer.ReadIntoStore(store, stream); // referenced EntityReference.entity 1002 is already deserialized
        IsNull(result.error);
        
        AreEqual(2, store.Count);
        
        var entity1 = store.GetEntityById(1);
        AreEqual(1002, entity1.GetComponent<LinkComponent>().entity.Id);
        
        var expected = new BitSet(new[] { StructInfo<LinkComponent>.Index });
        IsTrue(expected.Equals(store.OwnerMask(1)));
        IsTrue(expected.Equals(store.LinkedMask(1002)));
        
        Entity entityRef = store.GetEntityById(1002);
        IsFalse(entityRef.IsNull);
        
        var incomingLinks = entityRef.GetIncomingLinks<LinkComponent>();
        AreEqual(1, incomingLinks.Count);
        AreEqual(1, incomingLinks[0].Entity.Id);
        
        entityRef.DeleteEntity();
        
        IsFalse(entity1.HasComponent<LinkComponent>());
    }

}

}