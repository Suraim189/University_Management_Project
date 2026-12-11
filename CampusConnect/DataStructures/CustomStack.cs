namespace CampusConnect.DataStructures;

/// <summary>
/// Array-backed LIFO stack. Used for undo/redo and recent history.
/// </summary>
public sealed class CustomStack<T>
{
    private T[] _items;

    public CustomStack(int initialCapacity = 4)
    {
        if (initialCapacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(initialCapacity));
        }

        _items = new T[initialCapacity];
    }

    public int Count { get; private set; }

    public bool IsEmpty => Count == 0;

    /// <summary>Pushes a value. Amortized O(1).</summary>
    public void Push(T value)
    {
        if (Count == _items.Length)
        {
            Grow();
        }

        _items[Count] = value;
        Count++;
    }

    /// <summary>Removes and returns the top value. O(1).</summary>
    public T Pop()
    {
        if (Count == 0)
        {
            throw new InvalidOperationException("The stack is empty.");
        }

        Count--;
        T value = _items[Count];
        _items[Count] = default!;
        return value;
    }

    /// <summary>Returns the top value without removing it. O(1).</summary>
    public T Peek()
    {
        if (Count == 0)
        {
            throw new InvalidOperationException("The stack is empty.");
        }

        return _items[Count - 1];
    }

    public void Clear()
    {
        for (int i = 0; i < Count; i++)
        {
            _items[i] = default!;
        }

        Count = 0;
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
