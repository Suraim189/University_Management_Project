using CampusConnect.DataStructures;
using Xunit;

namespace CampusConnect.Tests;

public sealed class CustomLinkedListTests
{
    [Fact]
    public void AddFirstAndAddLast_KeepExpectedOrder()
    {
        CustomLinkedList<int> list = new();
        list.AddLast(2);
        list.AddLast(3);
        list.AddFirst(1);

        Assert.Equal(3, list.Count);
        Assert.Equal(new[] { 1, 2, 3 }, list.ToArray());
    }

    [Fact]
    public void InsertAt_HandlesHeadMiddleAndTail()
    {
        CustomLinkedList<int> list = new();
        list.AddLast(1);
        list.AddLast(3);

        list.InsertAt(1, 2);
        list.InsertAt(0, 0);
        list.InsertAt(4, 4);

        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, list.ToArray());
    }

    [Fact]
    public void InsertAt_InvalidIndex_Throws()
    {
        CustomLinkedList<int> list = new();
        list.AddLast(1);

        Assert.Throws<ArgumentOutOfRangeException>(() => list.InsertAt(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => list.InsertAt(2, 0));
    }

    [Fact]
    public void Remove_RemovesFirstMatchAndKeepsTailConsistent()
    {
        CustomLinkedList<int> list = new();
        list.AddLast(1);
        list.AddLast(2);
        list.AddLast(3);

        Assert.True(list.Remove(2));
        Assert.False(list.Remove(99));
        list.AddLast(4);

        Assert.Equal(new[] { 1, 3, 4 }, list.ToArray());
    }

    [Fact]
    public void RemoveAt_HandlesFirstMiddleAndLast()
    {
        CustomLinkedList<int> list = new();
        list.AddLast(1);
        list.AddLast(2);
        list.AddLast(3);

        Assert.True(list.RemoveAt(1));
        Assert.Equal(new[] { 1, 3 }, list.ToArray());
        Assert.True(list.RemoveAt(0));
        Assert.Equal(new[] { 3 }, list.ToArray());

        list.AddLast(4);
        Assert.True(list.RemoveAt(1));
        list.AddLast(5);

        Assert.Equal(new[] { 3, 5 }, list.ToArray());
        Assert.False(list.RemoveAt(5));
    }

    [Fact]
    public void GetUpdateIndexOfAndContains_Work()
    {
        CustomLinkedList<string> list = new();
        list.AddLast("a");
        list.AddLast("b");
        list.AddLast("c");

        Assert.Equal("b", list.GetAt(1));
        Assert.True(list.UpdateAt(1, "B"));
        Assert.False(list.UpdateAt(9, "x"));
        Assert.Equal(1, list.IndexOf("B"));
        Assert.Equal(-1, list.IndexOf("missing"));
        Assert.True(list.Contains("c"));
        Assert.False(list.Contains("z"));
    }

    [Fact]
    public void ToArray_ReturnsCopyNotInternalNodes()
    {
        CustomLinkedList<int> list = new();
        list.AddLast(1);
        list.AddLast(2);

        int[] copy = list.ToArray();
        copy[0] = 99;

        Assert.Equal(new[] { 1, 2 }, list.ToArray());
    }

    [Fact]
    public void EmptyList_BehavesSafely()
    {
        CustomLinkedList<int> list = new();

        Assert.True(list.IsEmpty);
        Assert.Equal(0, list.Count);
        Assert.Empty(list.ToArray());
        Assert.False(list.Remove(1));
        Assert.False(list.RemoveAt(0));
        Assert.Equal(-1, list.IndexOf(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => list.GetAt(0));

        list.AddLast(1);
        list.Clear();

        Assert.True(list.IsEmpty);
        Assert.Empty(list.ToArray());
    }
}
