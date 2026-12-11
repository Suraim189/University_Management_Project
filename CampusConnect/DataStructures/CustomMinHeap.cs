using System.Collections.Generic;

namespace CampusConnect.DataStructures;

/// <summary>
/// Array-backed binary min-heap. Insert and extract are O(log n); peek is O(1).
/// </summary>
public sealed class CustomMinHeap<T>
{
    private T[] _items;
    private readonly IComparer<T> _comparer;

    public CustomMinHeap()
        : this(Comparer<T>.Default)
    {
    }

    public CustomMinHeap(int initialCapacity)
        : this(Comparer<T>.Default, initialCapacity)
    {
    }

    public CustomMinHeap(IComparer<T> comparer, int initialCapacity = 4)
    {
        if (initialCapacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(initialCapacity));
        }

        _comparer = comparer ?? throw new ArgumentNullException(nameof(comparer));
        _items = new T[initialCapacity];
    }

    public int Count { get; private set; }

    public bool IsEmpty => Count == 0;

    /// <summary>Inserts a value. O(log n).</summary>
    public void Insert(T value)
    {
        if (Count == _items.Length)
        {
            Grow();
        }

        _items[Count] = value;
        SiftUp(Count);
        Count++;
    }

    /// <summary>Returns the smallest value without removing it. O(1).</summary>
    public T Peek()
    {
        if (Count == 0)
        {
            throw new InvalidOperationException("The heap is empty.");
        }

        return _items[0];
    }

    /// <summary>Removes and returns the smallest value. O(log n).</summary>
    public T Extract()
    {
        if (Count == 0)
        {
            throw new InvalidOperationException("The heap is empty.");
        }

        T root = _items[0];
        Count--;

        if (Count > 0)
        {
            _items[0] = _items[Count];
            _items[Count] = default!;
            SiftDown(0);
        }
        else
        {
            _items[0] = default!;
        }

        return root;
    }

    /// <summary>Returns a copy of the heap array. O(n).</summary>
    public T[] ToArray()
    {
        T[] copy = new T[Count];

        for (int i = 0; i < Count; i++)
        {
            copy[i] = _items[i];
        }

        return copy;
    }

    public void Clear()
    {
        for (int i = 0; i < Count; i++)
        {
            _items[i] = default!;
        }

        Count = 0;
    }

    private void SiftUp(int index)
    {
        while (index > 0)
        {
            int parent = (index - 1) / 2;

            if (_comparer.Compare(_items[index], _items[parent]) >= 0)
            {
                break;
            }

            Swap(index, parent);
            index = parent;
        }
    }

    private void SiftDown(int index)
    {
        while (true)
        {
            int left = (index * 2) + 1;

            if (left >= Count)
            {
                break;
            }

            int smallest = left;
            int right = left + 1;

            if (right < Count && _comparer.Compare(_items[right], _items[left]) < 0)
            {
                smallest = right;
            }

            if (_comparer.Compare(_items[index], _items[smallest]) <= 0)
            {
                break;
            }

            Swap(index, smallest);
            index = smallest;
        }
    }

    private void Swap(int first, int second)
    {
        T temporary = _items[first];
        _items[first] = _items[second];
        _items[second] = temporary;
    }

    private void Grow()
    {
        T[] larger = new T[_items.Length * 2];

        for (int i = 0; i < _items.Length; i++)
        {
            larger[i] = _items[i];
        }

        _items = larger;
    }
}
