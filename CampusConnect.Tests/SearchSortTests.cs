using System.Collections.Generic;
using CampusConnect.Algorithms;
using Xunit;

namespace CampusConnect.Tests;

public sealed class SearchSortTests
{
    private static readonly int[][] Datasets =
    {
        Array.Empty<int>(),
        new[] { 1 },
        new[] { 1, 2, 3, 4 },
        new[] { 4, 3, 2, 1 },
        new[] { 5, 1, 5, 3, 2, 2 },
        new[] { -3, 0, -3, 7, 2 },
        CreateDescending(100)
    };

    [Fact]
    public void LinearSearch_FindsFirstMatch()
    {
        int[] values = { 4, 8, 15, 16, 23, 42 };

        Assert.Equal(2, SearchAlgorithms.LinearSearch(values, value => value == 15));
        Assert.Equal(-1, SearchAlgorithms.LinearSearch(values, value => value == 99));
        Assert.Equal(-1, SearchAlgorithms.LinearSearch(Array.Empty<int>(), _ => true));
    }

    [Fact]
    public void BinarySearch_FindsBoundariesAndMissingKeys()
    {
        int[] sorted = { 1, 3, 5, 7, 9 };

        Assert.Equal(0, SearchAlgorithms.BinarySearch(sorted, 1));
        Assert.Equal(2, SearchAlgorithms.BinarySearch(sorted, 5));
        Assert.Equal(4, SearchAlgorithms.BinarySearch(sorted, 9));
        Assert.Equal(-1, SearchAlgorithms.BinarySearch(sorted, 6));
        Assert.Equal(-1, SearchAlgorithms.BinarySearch(sorted, 0));
        Assert.Equal(-1, SearchAlgorithms.BinarySearch(sorted, 10));
        Assert.Equal(-1, SearchAlgorithms.BinarySearch(Array.Empty<int>(), 1));
    }

    [Fact]
    public void AllSorts_ProduceAscendingOrderForEveryDataset()
    {
        Action<int[], IComparer<int>?>[] sorts =
        {
            (items, order) => SortAlgorithms.BubbleSort(items, order),
            (items, order) => SortAlgorithms.SelectionSort(items, order),
            (items, order) => SortAlgorithms.InsertionSort(items, order),
            (items, order) => SortAlgorithms.MergeSort(items, order),
            (items, order) => SortAlgorithms.QuickSort(items, order)
        };

        foreach (int[] dataset in Datasets)
        {
            foreach (Action<int[], IComparer<int>?> sort in sorts)
            {
                int[] copy = (int[])dataset.Clone();
                sort(copy, null);
                AssertSorted(copy);
            }
        }
    }

    [Fact]
    public void BubbleInsertionAndMergeSort_AreStable()
    {
        AssertStable((items, comparer) => SortAlgorithms.BubbleSort(items, comparer));
        AssertStable((items, comparer) => SortAlgorithms.InsertionSort(items, comparer));
        AssertStable((items, comparer) => SortAlgorithms.MergeSort(items, comparer));
    }

    [Fact]
    public void SortAlgorithms_RespectCustomComparer()
    {
        int[] values = { 2, 9, 4, 7, 1 };
        IComparer<int> descending = Comparer<int>.Create((left, right) => right.CompareTo(left));

        SortAlgorithms.QuickSort(values, descending);

        Assert.Equal(new[] { 9, 7, 4, 2, 1 }, values);
    }

    [Fact]
    public void Sorts_HandleAlreadySortedAndDuplicateHeavyData()
    {
        int[] sorted = CreateAscending(500);
        int[] duplicates = new int[500];

        for (int i = 0; i < duplicates.Length; i++)
        {
            duplicates[i] = i % 3;
        }

        SortAlgorithms.QuickSort(sorted);
        SortAlgorithms.MergeSort(duplicates);

        AssertSorted(sorted);
        AssertSorted(duplicates);
    }

    private static void AssertStable(Action<TaggedValue[], IComparer<TaggedValue>?> sort)
    {
        TaggedValue[] values =
        {
            new(2, "a"),
            new(1, "x"),
            new(2, "b"),
            new(1, "y"),
            new(2, "c")
        };

        sort(values, new TaggedValueComparer());

        Assert.Equal(
            new[] { "x", "y", "a", "b", "c" },
            GetTags(values));
    }

    private static string[] GetTags(TaggedValue[] values)
    {
        string[] tags = new string[values.Length];

        for (int i = 0; i < values.Length; i++)
        {
            tags[i] = values[i].Tag;
        }

        return tags;
    }

    private static void AssertSorted(int[] values)
    {
        for (int i = 1; i < values.Length; i++)
        {
            Assert.True(values[i - 1] <= values[i], "Values are not in ascending order.");
        }
    }

    private static int[] CreateDescending(int count)
    {
        int[] values = new int[count];

        for (int i = 0; i < count; i++)
        {
            values[i] = count - i;
        }

        return values;
    }

    private static int[] CreateAscending(int count)
    {
        int[] values = new int[count];

        for (int i = 0; i < count; i++)
        {
            values[i] = i;
        }

        return values;
    }

    private sealed class TaggedValue
    {
        public TaggedValue(int key, string tag)
        {
            Key = key;
            Tag = tag;
        }

        public int Key { get; }

        public string Tag { get; }
    }

    private sealed class TaggedValueComparer : IComparer<TaggedValue>
    {
        public int Compare(TaggedValue? x, TaggedValue? y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x is null)
            {
                return -1;
            }

            if (y is null)
            {
                return 1;
            }

            return x.Key.CompareTo(y.Key);
        }
    }
}
