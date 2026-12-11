using System.Collections.Generic;

namespace CampusConnect.Algorithms;

/// <summary>
/// Hand-written sorting algorithms. No built-in sort or LINQ ordering is used.
/// </summary>
public static class SortAlgorithms
{
    /// <summary>Bubble sort. Stable. O(n²); O(n) best with early exit.</summary>
    public static void BubbleSort<T>(T[] items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        IComparer<T> order = comparer ?? Comparer<T>.Default;

        for (int end = items.Length - 1; end > 0; end--)
        {
            bool swapped = false;

            for (int i = 0; i < end; i++)
            {
                if (order.Compare(items[i], items[i + 1]) > 0)
                {
                    Swap(items, i, i + 1);
                    swapped = true;
                }
            }

            if (!swapped)
            {
                break;
            }
        }
    }

    /// <summary>Selection sort. Not stable. O(n²).</summary>
    public static void SelectionSort<T>(T[] items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        IComparer<T> order = comparer ?? Comparer<T>.Default;

        for (int start = 0; start < items.Length - 1; start++)
        {
            int smallest = start;

            for (int i = start + 1; i < items.Length; i++)
            {
                if (order.Compare(items[i], items[smallest]) < 0)
                {
                    smallest = i;
                }
            }

            if (smallest != start)
            {
                Swap(items, start, smallest);
            }
        }
    }

    /// <summary>Insertion sort. Stable. O(n²); O(n) best on sorted input.</summary>
    public static void InsertionSort<T>(T[] items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        IComparer<T> order = comparer ?? Comparer<T>.Default;
        InsertionSortRange(items, 0, items.Length - 1, order);
    }

    /// <summary>Merge sort. Stable. O(n log n).</summary>
    public static void MergeSort<T>(T[] items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (items.Length < 2)
        {
            return;
        }

        IComparer<T> order = comparer ?? Comparer<T>.Default;
        T[] buffer = new T[items.Length];
        MergeSortRange(items, buffer, 0, items.Length - 1, order);
    }

    /// <summary>Quick sort with median-of-three pivot. Average O(n log n); worst O(n²).</summary>
    public static void QuickSort<T>(T[] items, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (items.Length < 2)
        {
            return;
        }

        IComparer<T> order = comparer ?? Comparer<T>.Default;
        QuickSortRange(items, 0, items.Length - 1, order);
    }

    private static void MergeSortRange<T>(
        T[] items,
        T[] buffer,
        int low,
        int high,
        IComparer<T> comparer)
    {
        if (low >= high)
        {
            return;
        }

        int middle = low + ((high - low) / 2);
        MergeSortRange(items, buffer, low, middle, comparer);
        MergeSortRange(items, buffer, middle + 1, high, comparer);

        int left = low;
        int right = middle + 1;
        int target = low;

        while (left <= middle && right <= high)
        {
            buffer[target++] = comparer.Compare(items[left], items[right]) <= 0
                ? items[left++]
                : items[right++];
        }

        while (left <= middle)
        {
            buffer[target++] = items[left++];
        }

        while (right <= high)
        {
            buffer[target++] = items[right++];
        }

        for (int i = low; i <= high; i++)
        {
            items[i] = buffer[i];
        }
    }

    private static void QuickSortRange<T>(
        T[] items,
        int low,
        int high,
        IComparer<T> comparer)
    {
        while (low < high)
        {
            if (high - low < 16)
            {
                InsertionSortRange(items, low, high, comparer);
                return;
            }

            int middle = low + ((high - low) / 2);

            if (comparer.Compare(items[middle], items[low]) < 0)
            {
                Swap(items, middle, low);
            }

            if (comparer.Compare(items[high], items[low]) < 0)
            {
                Swap(items, high, low);
            }

            if (comparer.Compare(items[high], items[middle]) < 0)
            {
                Swap(items, high, middle);
            }

            T pivot = items[middle];
            int left = low;
            int right = high;

            while (left <= right)
            {
                while (comparer.Compare(items[left], pivot) < 0)
                {
                    left++;
                }

                while (comparer.Compare(items[right], pivot) > 0)
                {
                    right--;
                }

                if (left <= right)
                {
                    Swap(items, left, right);
                    left++;
                    right--;
                }
            }

            if (right - low < high - left)
            {
                QuickSortRange(items, low, right, comparer);
                low = left;
            }
            else
            {
                QuickSortRange(items, left, high, comparer);
                high = right;
            }
        }
    }

    private static void InsertionSortRange<T>(
        T[] items,
        int low,
        int high,
        IComparer<T> comparer)
    {
        for (int i = low + 1; i <= high; i++)
        {
            T key = items[i];
            int position = i - 1;

            while (position >= low && comparer.Compare(items[position], key) > 0)
            {
                items[position + 1] = items[position];
                position--;
            }

            items[position + 1] = key;
        }
    }

    private static void Swap<T>(T[] items, int first, int second)
    {
        T temporary = items[first];
        items[first] = items[second];
        items[second] = temporary;
    }
}
