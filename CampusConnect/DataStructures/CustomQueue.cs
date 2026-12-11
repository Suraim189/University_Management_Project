namespace CampusConnect.DataStructures;

/// <summary>
/// Array-backed circular FIFO queue. Used for reservation and event waiting lists.
/// </summary>
public sealed class CustomQueue<T>
{
    private T[] _items;
    private int _head;
    private int _tail;

    public CustomQueue(int initialCapacity = 4)
    {
        if (initialCapacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(initialCapacity));
        }

        _items = new T[initialCapacity];
    }

    public int Count { get; private set; }

    public bool IsEmpty => Count == 0;

    /// <summary>Adds to the back. Amortized O(1).</summary>
    public void Enqueue(T value)
    {
        if (Count == _items.Length)
        {
            Grow();
        }

        _items[_tail] = value;
        _tail = (_tail + 1) % _items.Length;
        Count++;
    }

    /// <summary>Removes and returns the front value. O(1).</summary>
    public T Dequeue()
    {
        if (Count == 0)
        {
            throw new InvalidOperationException("The queue is empty.");
        }

        T value = _items[_head];
        _items[_head] = default!;
        _head = (_head + 1) % _items.Length;
        Count--;
        return value;
    }

    /// <summary>Returns the front value without removing it. O(1).</summary>
    public T Peek()
    {
        if (Count == 0)
        {
            throw new InvalidOperationException("The queue is empty.");
        }

        return _items[_head];
    }

    public void Clear()
    {
        for (int i = 0; i < Count; i++)
        {
            _items[(_head + i) % _items.Length] = default!;
        }

        _head = 0;
        _tail = 0;
        Count = 0;
    }

    private void Grow()
    {
        T[] larger = new T[_items.Length * 2];

        for (int i = 0; i < Count; i++)
        {
            larger[i] = _items[(_head + i) % _items.Length];
        }

        _items = larger;
        _head = 0;
        _tail = Count;
    }
}
