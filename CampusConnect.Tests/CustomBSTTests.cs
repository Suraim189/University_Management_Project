using CampusConnect.DataStructures;
using Xunit;

namespace CampusConnect.Tests;

public sealed class CustomBSTTests
{
    private static CustomBST<int> CreateTree()
    {
        CustomBST<int> tree = new();

        foreach (int value in new[] { 50, 30, 70, 20, 40, 60, 80 })
        {
            Assert.True(tree.Insert(value));
        }

        return tree;
    }

    [Fact]
    public void InsertAndTraversals_AreCorrect()
    {
        CustomBST<int> tree = CreateTree();

        Assert.Equal(7, tree.Count);
        Assert.Equal(new[] { 20, 30, 40, 50, 60, 70, 80 }, tree.InOrder());
        Assert.Equal(new[] { 50, 30, 20, 40, 70, 60, 80 }, tree.PreOrder());
        Assert.Equal(new[] { 20, 40, 30, 60, 80, 70, 50 }, tree.PostOrder());
        Assert.Equal(20, tree.Min());
        Assert.Equal(80, tree.Max());
    }

    [Fact]
    public void DuplicateInsert_IsRejected()
    {
        CustomBST<int> tree = CreateTree();

        Assert.False(tree.Insert(50));
        Assert.Equal(7, tree.Count);
    }

    [Fact]
    public void SearchAndTryFind_Work()
    {
        CustomBST<int> tree = CreateTree();

        Assert.True(tree.Contains(40));
        Assert.False(tree.Contains(99));
        Assert.True(tree.TryFind(60, out int found));
        Assert.Equal(60, found);
        Assert.False(tree.TryFind(99, out _));
    }

    [Fact]
    public void Delete_HandlesLeafOneChildTwoChildrenAndMissing()
    {
        CustomBST<int> tree = CreateTree();

        Assert.True(tree.Delete(20));
        Assert.Equal(new[] { 30, 40, 50, 60, 70, 80 }, tree.InOrder());

        Assert.True(tree.Delete(30));
        Assert.Equal(new[] { 40, 50, 60, 70, 80 }, tree.InOrder());

        Assert.True(tree.Delete(50));
        Assert.Equal(new[] { 40, 60, 70, 80 }, tree.InOrder());

        Assert.False(tree.Delete(999));
        Assert.Equal(4, tree.Count);
    }

    [Fact]
    public void Delete_OneChildNode_PromotesChild()
    {
        CustomBST<int> tree = new();
        tree.Insert(50);
        tree.Insert(30);
        tree.Insert(20);

        Assert.True(tree.Delete(30));
        Assert.Equal(new[] { 20, 50 }, tree.InOrder());
    }

    [Fact]
    public void EmptyTree_ThrowsForMinMaxAndClears()
    {
        CustomBST<int> tree = new();

        Assert.Empty(tree.InOrder());
        Assert.Throws<InvalidOperationException>(() => tree.Min());
        Assert.Throws<InvalidOperationException>(() => tree.Max());

        tree.Insert(1);
        tree.Clear();

        Assert.True(tree.IsEmpty);
        Assert.Equal(0, tree.Count);
    }

    [Fact]
    public void CustomComparer_IsRespected()
    {
        CustomBST<string> tree = new(StringComparer.OrdinalIgnoreCase);
        tree.Insert("beta");
        tree.Insert("Alpha");
        tree.Insert("gamma");

        Assert.True(tree.Contains("ALPHA"));
        Assert.Equal(new[] { "Alpha", "beta", "gamma" }, tree.InOrder());
    }
}
