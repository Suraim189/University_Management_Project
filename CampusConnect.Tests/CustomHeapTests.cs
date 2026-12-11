using CampusConnect.DataStructures;
using Xunit;

namespace CampusConnect.Tests;

public sealed class CustomHeapTests
{
    [Fact]
    public void MinHeap_ExtractsAscending()
    {
        CustomMinHeap<int> heap = new(initialCapacity: 2);

        foreach (int value in new[] { 5, 1, 9, 3, 7, 2 })
        {
            heap.Insert(value);
        }

        Assert.Equal(1, heap.Peek());
        Assert.Equal(new[] { 1, 2, 3, 5, 7, 9 }, ExtractAll(heap));
    }

    [Fact]
    public void MaxHeap_ExtractsDescending()
    {
        CustomMaxHeap<int> heap = new(initialCapacity: 2);

        foreach (int value in new[] { 5, 1, 9, 3, 7, 2 })
        {
            heap.Insert(value);
        }

        Assert.Equal(9, heap.Peek());
        Assert.Equal(new[] { 9, 7, 5, 3, 2, 1 }, ExtractAll(heap));
    }

    [Fact]
    public void Heaps_HandleDuplicatesAndGrowth()
    {
        CustomMinHeap<int> min = new(initialCapacity: 1);
        CustomMaxHeap<int> max = new(initialCapacity: 1);

        for (int i = 0; i < 100; i++)
        {
            min.Insert(i % 5);
            max.Insert(i % 5);
        }

        int[] minValues = ExtractAll(min);
        int[] maxValues = ExtractAll(max);

        for (int i = 1; i < minValues.Length; i++)
        {
            Assert.True(minValues[i - 1] <= minValues[i]);
            Assert.True(maxValues[i - 1] >= maxValues[i]);
        }
    }

    [Fact]
    public void EmptyHeap_ThrowsAndClearWorks()
    {
        CustomMinHeap<int> min = new();
        CustomMaxHeap<int> max = new();

        Assert.Throws<InvalidOperationException>(() => min.Peek());
        Assert.Throws<InvalidOperationException>(() => min.Extract());
        Assert.Throws<InvalidOperationException>(() => max.Peek());
        Assert.Throws<InvalidOperationException>(() => max.Extract());

        min.Insert(1);
        max.Insert(1);
        min.Clear();
        max.Clear();

        Assert.True(min.IsEmpty);
        Assert.True(max.IsEmpty);
        Assert.Equal(0, min.Count);
        Assert.Equal(0, max.Count);
    }

    [Fact]
    public void ToArray_ReturnsCopy()
    {
        CustomMinHeap<int> heap = new();
        heap.Insert(1);
        heap.Insert(2);

        int[] copy = heap.ToArray();
        copy[0] = 99;

        Assert.Equal(2, heap.ToArray().Length);
        Assert.Equal(1, heap.Peek());
    }

    private static int[] ExtractAll(CustomMinHeap<int> heap)
    {
        int[] values = new int[heap.Count];

        for (int i = 0; i < values.Length; i++)
        {
            values[i] = heap.Extract();
        }

        return values;
    }

    private static int[] ExtractAll(CustomMaxHeap<int> heap)
    {
        int[] values = new int[heap.Count];

        for (int i = 0; i < values.Length; i++)
        {
            values[i] = heap.Extract();
        }

        return values;
    }
}
