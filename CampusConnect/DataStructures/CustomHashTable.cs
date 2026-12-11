using System.Collections.Generic;

namespace CampusConnect.DataStructures;

/// <summary>
/// Hash table with separate chaining and automatic rehashing. Buckets are
/// hand-written linked lists; average lookup is O(1), worst case O(n).
/// </summary>
public sealed class CustomHashTable<TKey, TValue>
    where TKey : notnull
{
    private sealed class Entry
    {
        public Entry(TKey key, TValue value)
        {
            Key = key;
            Value = value;
        }

        public TKey Key { get; }

        public TValue Value { get; set; }
    }

    private const double MaximumLoadFactor = 0.75;

    private readonly IEqualityComparer<TKey> _comparer;
    private CustomLinkedList<Entry>?[] _buckets;

    public CustomHashTable(int initialCapacity = 17, IEqualityComparer<TKey>? comparer = null)
    {
        if (initialCapacity < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(initialCapacity));
        }

        _buckets = new CustomLinkedList<Entry>?[initialCapacity];
        _comparer = comparer ?? EqualityComparer<TKey>.Default;
    }

    public int Count { get; private set; }

    public double LoadFactor => (double)Count / _buckets.Length;

    /// <summary>Adds a unique key. Duplicate keys throw. Average O(1).</summary>
    public void Add(TKey key, TValue value)
    {
        if (TryFindEntry(key, out _, out _))
        {
            throw new ArgumentException("An item with the same key has already been added.", nameof(key));
        }

        InsertEntry(key, value);
        Count++;

        if (LoadFactor > MaximumLoadFactor)
        {
            Resize(NextPrime(_buckets.Length * 2));
        }
    }

    /// <summary>Finds a value by key. Average O(1).</summary>
    public bool TryGet(TKey key, out TValue value)
    {
        if (TryFindEntry(key, out Entry? entry, out _))
        {
            value = entry!.Value;
            return true;
        }

        value = default!;
        return false;
    }

    /// <summary>Updates an existing key. Throws when the key is missing. Average O(1).</summary>
    public void Update(TKey key, TValue value)
    {
        if (!TryFindEntry(key, out Entry? entry, out _))
        {
            throw new KeyNotFoundException($"The key '{key}' was not found.");
        }

        entry!.Value = value;
    }

    /// <summary>Removes a key. Average O(1).</summary>
    public bool Remove(TKey key)
    {
        if (!TryFindEntry(key, out _, out int bucketIndex, out int entryIndex))
        {
            return false;
        }

        _buckets[bucketIndex]!.RemoveAt(entryIndex);
        Count--;
        return true;
    }

    public bool ContainsKey(TKey key) => TryFindEntry(key, out _, out _);

    public TKey[] Keys()
    {
        TKey[] result = new TKey[Count];
        int index = 0;

        for (int bucket = 0; bucket < _buckets.Length; bucket++)
        {
            Entry[] entries = GetBucketEntries(bucket);

            for (int i = 0; i < entries.Length; i++)
            {
                result[index++] = entries[i].Key;
            }
        }

        return result;
    }

    public TValue[] Values()
    {
        TValue[] result = new TValue[Count];
        int index = 0;

        for (int bucket = 0; bucket < _buckets.Length; bucket++)
        {
            Entry[] entries = GetBucketEntries(bucket);

            for (int i = 0; i < entries.Length; i++)
            {
                result[index++] = entries[i].Value;
            }
        }

        return result;
    }

    public void Clear()
    {
        _buckets = new CustomLinkedList<Entry>?[_buckets.Length];
        Count = 0;
    }

    private bool TryFindEntry(TKey key, out Entry? entry, out int bucketIndex)
    {
        return TryFindEntry(key, out entry, out bucketIndex, out _);
    }

    private bool TryFindEntry(
        TKey key,
        out Entry? entry,
        out int bucketIndex,
        out int entryIndex)
    {
        ArgumentNullException.ThrowIfNull(key);

        bucketIndex = GetBucketIndex(key, _buckets.Length);
        entryIndex = -1;
        entry = null;

        CustomLinkedList<Entry>? bucket = _buckets[bucketIndex];

        if (bucket is null)
        {
            return false;
        }

        Entry[] entries = bucket.ToArray();

        for (int i = 0; i < entries.Length; i++)
        {
            if (_comparer.Equals(entries[i].Key, key))
            {
                entry = entries[i];
                entryIndex = i;
                return true;
            }
        }

        return false;
    }

    private void InsertEntry(TKey key, TValue value)
    {
        int bucketIndex = GetBucketIndex(key, _buckets.Length);
        CustomLinkedList<Entry> bucket = _buckets[bucketIndex] ??= new CustomLinkedList<Entry>();
        bucket.AddLast(new Entry(key, value));
    }

    private void Resize(int newCapacity)
    {
        CustomLinkedList<Entry>?[] oldBuckets = _buckets;
        _buckets = new CustomLinkedList<Entry>?[newCapacity];

        for (int bucket = 0; bucket < oldBuckets.Length; bucket++)
        {
            CustomLinkedList<Entry>? entries = oldBuckets[bucket];

            if (entries is null)
            {
                continue;
            }

            Entry[] items = entries.ToArray();

            for (int i = 0; i < items.Length; i++)
            {
                int newBucket = GetBucketIndex(items[i].Key, newCapacity);
                CustomLinkedList<Entry> target =
                    _buckets[newBucket] ??= new CustomLinkedList<Entry>();
                target.AddLast(items[i]);
            }
        }
    }

    private int GetBucketIndex(TKey key, int bucketCount)
    {
        int hash = _comparer.GetHashCode(key);
        return (hash & 0x7FFFFFFF) % bucketCount;
    }

    private Entry[] GetBucketEntries(int bucketIndex)
    {
        CustomLinkedList<Entry>? bucket = _buckets[bucketIndex];
        return bucket is null ? Array.Empty<Entry>() : bucket.ToArray();
    }

    private static int NextPrime(int candidate)
    {
        if (candidate <= 2)
        {
            return 3;
        }

        if (candidate % 2 == 0)
        {
            candidate++;
        }

        while (!IsPrime(candidate))
        {
            candidate += 2;
        }

        return candidate;
    }

    private static bool IsPrime(int value)
    {
        if (value < 2)
        {
            return false;
        }

        if (value % 2 == 0)
        {
            return value == 2;
        }

        for (int divisor = 3; divisor * divisor <= value; divisor += 2)
        {
            if (value % divisor == 0)
            {
                return false;
            }
        }

        return true;
    }
}
