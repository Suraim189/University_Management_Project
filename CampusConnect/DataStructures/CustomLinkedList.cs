using System.Collections.Generic;

namespace CampusConnect.DataStructures;

/// <summary>
/// Singly linked list implemented with hand-written nodes. This is the
/// authoritative record collection for CampusConnect entities.
/// </summary>
public sealed class CustomLinkedList<T>
{
    private sealed class Node
    {
        public Node(T value)
        {
            Value = value;
        }

        public T Value { get; set; }

        public Node? Next { get; set; }
    }

    private Node? _head;
    private Node? _tail;

    public int Count { get; private set; }

    public bool IsEmpty => Count == 0;

    /// <summary>Adds a value at the front. O(1).</summary>
    public void AddFirst(T value)
    {
        Node node = new(value)
        {
            Next = _head
        };

        _head = node;

        if (_tail is null)
        {
            _tail = node;
        }

        Count++;
    }

    /// <summary>Adds a value at the end. O(1) because a tail node is kept.</summary>
    public void AddLast(T value)
    {
        Node node = new(value);

        if (_tail is null)
        {
            _head = node;
            _tail = node;
        }
        else
        {
            _tail.Next = node;
            _tail = node;
        }

        Count++;
    }

    /// <summary>Inserts at 0..Count. O(n) except at the ends.</summary>
    public void InsertAt(int index, T value)
    {
        if (index < 0 || index > Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        if (index == 0)
        {
            AddFirst(value);
            return;
        }

        if (index == Count)
        {
            AddLast(value);
            return;
        }

        Node previous = _head!;

        for (int i = 0; i < index - 1; i++)
        {
            previous = previous.Next!;
        }

        previous.Next = new Node(value)
        {
            Next = previous.Next
        };

        Count++;
    }

    /// <summary>Removes the first matching value. O(n).</summary>
    public bool Remove(T value)
    {
        Node? previous = null;
        Node? current = _head;

        while (current is not null)
        {
            if (EqualityComparer<T>.Default.Equals(current.Value, value))
            {
                if (previous is null)
                {
                    _head = current.Next;
                }
                else
                {
                    previous.Next = current.Next;
                }

                if (ReferenceEquals(current, _tail))
                {
                    _tail = previous;
                }

                Count--;
                return true;
            }

            previous = current;
            current = current.Next;
        }

        return false;
    }

    /// <summary>Removes the item at a valid index. Returns false for an invalid index. O(n).</summary>
    public bool RemoveAt(int index)
    {
        if (index < 0 || index >= Count)
        {
            return false;
        }

        if (index == 0)
        {
            _head = _head!.Next;

            if (_head is null)
            {
                _tail = null;
            }

            Count--;
            return true;
        }

        Node previous = _head!;

        for (int i = 0; i < index - 1; i++)
        {
            previous = previous.Next!;
        }

        Node current = previous.Next!;
        previous.Next = current.Next;

        if (ReferenceEquals(current, _tail))
        {
            _tail = previous;
        }

        Count--;
        return true;
    }

    /// <summary>Returns the value at a valid index. O(n).</summary>
    public T GetAt(int index)
    {
        if (index < 0 || index >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        Node current = _head!;

        for (int i = 0; i < index; i++)
        {
            current = current.Next!;
        }

        return current.Value;
    }

    /// <summary>Updates a value at a valid index. Returns false for an invalid index. O(n).</summary>
    public bool UpdateAt(int index, T value)
    {
        if (index < 0 || index >= Count)
        {
            return false;
        }

        Node current = _head!;

        for (int i = 0; i < index; i++)
        {
            current = current.Next!;
        }

        current.Value = value;
        return true;
    }

    /// <summary>Returns the first index of a value, or -1. O(n).</summary>
    public int IndexOf(T value)
    {
        int index = 0;
        Node? current = _head;

        while (current is not null)
        {
            if (EqualityComparer<T>.Default.Equals(current.Value, value))
            {
                return index;
            }

            current = current.Next;
            index++;
        }

        return -1;
    }

    public bool Contains(T value) => IndexOf(value) >= 0;

    /// <summary>Copies values into a new array; internal nodes are never exposed. O(n).</summary>
    public T[] ToArray()
    {
        T[] result = new T[Count];
        Node? current = _head;
        int index = 0;

        while (current is not null)
        {
            result[index++] = current.Value;
            current = current.Next;
        }

        return result;
    }

    public void Clear()
    {
        _head = null;
        _tail = null;
        Count = 0;
    }
}
