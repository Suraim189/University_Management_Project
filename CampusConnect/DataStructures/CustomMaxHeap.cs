using System.Collections.Generic;

namespace CampusConnect.DataStructures;

/// <summary>
/// Array-backed binary max-heap implemented by reversing the comparer of
/// <see cref="CustomMinHeap{T}"/>. Insert and extract are O(log n).
/// </summary>
public sealed class CustomMaxHeap<T>
{
    private readonly CustomMinHeap<T> _heap;

    public CustomMaxHeap()
        : this(Comparer<T>.Default)
    {
    }

    public CustomMaxHeap(int initialCapacity)
        : this(Comparer<T>.Default, initialCapacity)
    {
    }

    public CustomMaxHeap(IComparer<T> comparer, int initialCapacity = 4)
    {
        if (comparer is null)
        {
            throw new ArgumentNullException(nameof(comparer));
        }

        _heap = new CustomMinHeap<T>(new ReverseComparer<T>(comparer), initialCapacity);
    }

    public int Count => _heap.Count;

    public bool IsEmpty => _heap.IsEmpty;

    /// <summary>Inserts a value. O(log n).</summary>
    public void Insert(T value) => _heap.Insert(value);

    /// <summary>Returns the largest value without removing it. O(1).</summary>
    public T Peek() => _heap.Peek();

    /// <summary>Removes and returns the largest value. O(log n).</summary>
    public T Extract() => _heap.Extract();

    /// <summary>Returns a copy of the heap array. O(n).</summary>
    public T[] ToArray() => _heap.ToArray();

    public void Clear() => _heap.Clear();

    private sealed class ReverseComparer<TValue> : IComparer<TValue>
    {
        private readonly IComparer<TValue> _inner;

        public ReverseComparer(IComparer<TValue> inner)
        {
            _inner = inner;
        }

        public int Compare(TValue? x, TValue? y) => _inner.Compare(y!, x!);
    }
}
