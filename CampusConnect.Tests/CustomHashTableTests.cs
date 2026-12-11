using System.Collections.Generic;
using CampusConnect.DataStructures;
using Xunit;

namespace CampusConnect.Tests;

public sealed class CustomHashTableTests
{
    [Fact]
    public void AddGetUpdateRemove_Work()
    {
        CustomHashTable<string, int> table = new();

        table.Add("one", 1);
        table.Add("two", 2);

        Assert.True(table.TryGet("one", out int one));
        Assert.Equal(1, one);
        Assert.True(table.ContainsKey("two"));
        Assert.False(table.ContainsKey("three"));
        Assert.False(table.TryGet("three", out _));

        table.Update("two", 22);
        Assert.True(table.TryGet("two", out int updated));
        Assert.Equal(22, updated);

        Assert.True(table.Remove("one"));
        Assert.False(table.Remove("one"));
        Assert.Equal(1, table.Count);
    }

    [Fact]
    public void DuplicateAddAndMissingUpdate_Throw()
    {
        CustomHashTable<string, int> table = new();
        table.Add("key", 1);

        Assert.Throws<ArgumentException>(() => table.Add("key", 2));
        Assert.Throws<KeyNotFoundException>(() => table.Update("missing", 2));
    }

    [Fact]
    public void Resize_PreservesEveryEntry()
    {
        CustomHashTable<string, int> table = new(initialCapacity: 3);

        for (int i = 0; i < 50; i++)
        {
            table.Add($"key-{i}", i);
        }

        Assert.Equal(50, table.Count);
        Assert.True(table.LoadFactor <= 0.75);

        for (int i = 0; i < 50; i++)
        {
            Assert.True(table.TryGet($"key-{i}", out int value));
            Assert.Equal(i, value);
        }
    }

    [Fact]
    public void Collisions_AreHandledByChaining()
    {
        CustomHashTable<string, int> table = new(initialCapacity: 3, new ConstantHashComparer());

        for (int i = 0; i < 10; i++)
        {
            table.Add($"key-{i}", i);
        }

        Assert.Equal(10, table.Count);
        Assert.True(table.TryGet("key-5", out int five));
        Assert.Equal(5, five);

        table.Update("key-5", 55);
        Assert.True(table.TryGet("key-5", out int updated));
        Assert.Equal(55, updated);

        Assert.True(table.Remove("key-5"));
        Assert.False(table.ContainsKey("key-5"));
        Assert.Equal(9, table.Count);
    }

    [Fact]
    public void NullKey_IsRejected()
    {
        CustomHashTable<string, int> table = new();

        Assert.Throws<ArgumentNullException>(() => table.Add(null!, 1));
        Assert.Throws<ArgumentNullException>(() => table.TryGet(null!, out _));
    }

    [Fact]
    public void KeysValuesAndClear_Work()
    {
        CustomHashTable<string, int> table = new();
        table.Add("a", 1);
        table.Add("b", 2);
        table.Add("c", 3);

        string[] keys = table.Keys();
        int[] values = table.Values();

        Assert.Equal(3, keys.Length);
        Assert.Equal(3, values.Length);
        Assert.Contains("a", keys);
        Assert.Contains(2, values);

        table.Clear();

        Assert.Equal(0, table.Count);
        Assert.Empty(table.Keys());
        Assert.Empty(table.Values());
    }

    private sealed class ConstantHashComparer : IEqualityComparer<string>
    {
        public bool Equals(string? x, string? y) => string.Equals(x, y, StringComparison.Ordinal);

        public int GetHashCode(string obj) => 7;
    }
}
