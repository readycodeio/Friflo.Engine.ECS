// Copyright (c) ReadyM / ReadyCode Limited. All rights reserved.
// Friflo.Engine.ECS fork addition.

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Friflo.Engine.ECS.Utils;
using Friflo.Json.Burst;
using Friflo.Json.Fliox;
using Friflo.Json.Fliox.Mapper;

// ReSharper disable once CheckNamespace
namespace Friflo.Engine.ECS;

/// <summary>
/// A column the host owns outright: capacity x stride bytes of native memory, for a component that is plain bytes and
/// has no managed type anywhere. The ECS zeroes, moves and copies it as bytes, and nothing outside the ECS is called to
/// store it. Its address is handed out: every runtime reads and writes a slot directly. The address stays valid until
/// the archetype next grows or shrinks, as a resize moves the memory.
/// </summary>
public sealed unsafe class RawStructHeap : StructHeap
{
    private byte* data;
    private int capacity;

    /// <summary>Bytes per component.</summary>
    public readonly int Stride;

    internal RawStructHeap(int structIndex, int stride, int capacity)
        : base(structIndex)
    {
        if (stride <= 0)
            throw new ArgumentOutOfRangeException(nameof(stride), stride, "A raw component takes at least one byte.");

        Stride = stride;
        this.capacity = capacity;
        data = (byte*)Marshal.AllocHGlobal((IntPtr)((long)capacity * stride));
        Unsafe.InitBlockUnaligned(data, 0, (uint)(capacity * stride));
    }

    ~RawStructHeap()
    {
        if (data != null)
            Marshal.FreeHGlobal((IntPtr)data);
        data = null;
    }

    public override IntPtr GetComponentPointer(int index) => (IntPtr)(data + (long)index * Stride);

    protected override int ComponentsLength => capacity;

    internal override void ResizeComponents(int newCapacity, int count)
    {
        data = (byte*)Marshal.ReAllocHGlobal((IntPtr)data, (IntPtr)((long)newCapacity * Stride));
        if (newCapacity > count)
            Unsafe.InitBlockUnaligned(data + (long)count * Stride, 0, (uint)((newCapacity - count) * Stride));
        capacity = newCapacity;
    }

    internal override void MoveComponent(int from, int to)
        => Buffer.MemoryCopy(data + (long)from * Stride, data + (long)to * Stride, Stride, Stride);

    internal override void CopyComponentTo(int sourcePos, StructHeap targetHeap, int targetPos)
    {
        var target = (RawStructHeap)targetHeap;
        Buffer.MemoryCopy(data + (long)sourcePos * Stride, target.data + (long)targetPos * Stride, Stride, Stride);
    }

    // A raw component never carries an ECS index: the same copy
    internal override void CopyComponent(int sourcePos, StructHeap targetHeap, int targetPos, in CopyContext context, in BitSet updateIndexTypes)
        => CopyComponentTo(sourcePos, targetHeap, targetPos);

    internal override void SetComponentDefault(int compIndex) => Unsafe.InitBlockUnaligned(data + (long)compIndex * Stride, 0, (uint)Stride);

    internal override void SetComponentsDefault(int compIndexStart, int count)
        => Unsafe.InitBlockUnaligned(data + (long)compIndexStart * Stride, 0, (uint)(count * Stride));

    internal override void StashComponent(int compIndex)
        => throw new NotSupportedException("Stash is not supported for raw components.");

    internal override Array? ComponentArray => null;
    internal override void UpdateIndex(Entity entity) { }
    internal override void AddIndex(Entity entity) { }
    internal override void RemoveIndex(Entity entity) { }

    // A batch carries no value for a raw component, so an entity created from one starts as zero bytes: its slot may
    // hold what a deleted entity left there
    internal override void SetBatchComponent(BatchComponent[] batchComponents, int compIndex) => SetComponentDefault(compIndex);

    internal override Type StructType => typeof(ModComponentMarker);

    public override object GetStashDebug() => "(raw component stash - bytes)";

    internal override object GetComponentDebug(int compIndex) => $"(raw component [{compIndex}] - {Stride} bytes)";

    internal override Bytes Write(ObjectWriter writer, int compIndex)
        => throw new NotSupportedException("JSON serialization is not supported for raw components.");

    internal override void Read(ObjectReader reader, int compIndex, JsonValue json)
        => throw new NotSupportedException("JSON deserialization is not supported for raw components.");

    internal override bool GetComponentMember<TField>(int compIndex, MemberPath memberPath, out TField value, out Exception exception)
    {
        exception = new NotSupportedException("Member access is not supported for raw components.");
        value = default!;
        return false;
    }

    internal override bool SetComponentMember<TField>(Entity entity, MemberPath memberPath, TField value, Delegate onMemberChanged, out Exception exception)
    {
        exception = new NotSupportedException("Member access is not supported for raw components.");
        return false;
    }
}
