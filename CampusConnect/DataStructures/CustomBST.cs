using System.Collections.Generic;

namespace CampusConnect.DataStructures;

/// <summary>
/// Unbalanced binary search tree with duplicate-key rejection and recursive
/// traversals. Average O(log n); worst case O(n) for skewed input.
/// </summary>
public sealed class CustomBST<T>
{
    private sealed class Node
    {
        public Node(T value)
        {
            Value = value;
        }

        public T Value { get; set; }

        public Node? Left { get; set; }

        public Node? Right { get; set; }
    }

    private readonly IComparer<T> _comparer;
    private Node? _root;

    public CustomBST()
        : this(Comparer<T>.Default)
    {
    }

    public CustomBST(IComparer<T> comparer)
    {
        _comparer = comparer ?? throw new ArgumentNullException(nameof(comparer));
    }

    public int Count { get; private set; }

    public bool IsEmpty => Count == 0;

    /// <summary>Inserts a value. Returns false when the key already exists. Average O(log n).</summary>
    public bool Insert(T value)
    {
        if (_root is null)
        {
            _root = new Node(value);
            Count++;
            return true;
        }

        Node current = _root;

        while (true)
        {
            int comparison = _comparer.Compare(value, current.Value);

            if (comparison == 0)
            {
                return false;
            }

            if (comparison < 0)
            {
                if (current.Left is null)
                {
                    current.Left = new Node(value);
                    Count++;
                    return true;
                }

                current = current.Left;
            }
            else
            {
                if (current.Right is null)
                {
                    current.Right = new Node(value);
                    Count++;
                    return true;
                }

                current = current.Right;
            }
        }
    }

    public bool Contains(T value) => TryFind(value, out _);

    /// <summary>Finds a value. Average O(log n).</summary>
    public bool TryFind(T value, out T found)
    {
        Node? current = _root;

        while (current is not null)
        {
            int comparison = _comparer.Compare(value, current.Value);

            if (comparison == 0)
            {
                found = current.Value;
                return true;
            }

            current = comparison < 0 ? current.Left : current.Right;
        }

        found = default!;
        return false;
    }

    /// <summary>Deletes a value and handles leaf, one-child and two-child nodes. Average O(log n).</summary>
    public bool Delete(T value)
    {
        bool removed = false;
        _root = DeleteNode(_root, value, ref removed);

        if (removed)
        {
            Count--;
        }

        return removed;
    }

    /// <summary>Smallest value. Throws when the tree is empty. O(log n) average.</summary>
    public T Min()
    {
        if (_root is null)
        {
            throw new InvalidOperationException("The tree is empty.");
        }

        return FindMin(_root).Value;
    }

    /// <summary>Largest value. Throws when the tree is empty. O(log n) average.</summary>
    public T Max()
    {
        if (_root is null)
        {
            throw new InvalidOperationException("The tree is empty.");
        }

        Node current = _root;

        while (current.Right is not null)
        {
            current = current.Right;
        }

        return current.Value;
    }

    /// <summary>Returns values in ascending order. O(n).</summary>
    public T[] InOrder()
    {
        T[] result = new T[Count];
        int index = 0;
        InOrder(_root, result, ref index);
        return result;
    }

    /// <summary>Returns values in pre-order. O(n).</summary>
    public T[] PreOrder()
    {
        T[] result = new T[Count];
        int index = 0;
        PreOrder(_root, result, ref index);
        return result;
    }

    /// <summary>Returns values in post-order. O(n).</summary>
    public T[] PostOrder()
    {
        T[] result = new T[Count];
        int index = 0;
        PostOrder(_root, result, ref index);
        return result;
    }

    public void Clear()
    {
        _root = null;
        Count = 0;
    }

    private Node? DeleteNode(Node? node, T value, ref bool removed)
    {
        if (node is null)
        {
            return null;
        }

        int comparison = _comparer.Compare(value, node.Value);

        if (comparison < 0)
        {
            node.Left = DeleteNode(node.Left, value, ref removed);
            return node;
        }

        if (comparison > 0)
        {
            node.Right = DeleteNode(node.Right, value, ref removed);
            return node;
        }

        removed = true;

        if (node.Left is null)
        {
            return node.Right;
        }

        if (node.Right is null)
        {
            return node.Left;
        }

        Node successor = FindMin(node.Right);
        node.Value = successor.Value;

        bool ignored = false;
        node.Right = DeleteNode(node.Right, successor.Value, ref ignored);
        return node;
    }

    private static Node FindMin(Node node)
    {
        Node current = node;

        while (current.Left is not null)
        {
            current = current.Left;
        }

        return current;
    }

    private void InOrder(Node? node, T[] result, ref int index)
    {
        if (node is null)
        {
            return;
        }

        InOrder(node.Left, result, ref index);
        result[index++] = node.Value;
        InOrder(node.Right, result, ref index);
    }

    private void PreOrder(Node? node, T[] result, ref int index)
    {
        if (node is null)
        {
            return;
        }

        result[index++] = node.Value;
        PreOrder(node.Left, result, ref index);
        PreOrder(node.Right, result, ref index);
    }

    private void PostOrder(Node? node, T[] result, ref int index)
    {
        if (node is null)
        {
            return;
        }

        PostOrder(node.Left, result, ref index);
        PostOrder(node.Right, result, ref index);
        result[index++] = node.Value;
    }
}
