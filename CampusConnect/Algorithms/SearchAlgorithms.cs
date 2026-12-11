using System.Collections.Generic;

namespace CampusConnect.Algorithms;

/// <summary>
/// Hand-written linear and binary search. Binary search requires data sorted
/// ascending by the same comparer.
/// </summary>
public static class SearchAlgorithms
{
    /// <summary>Finds the first matching item. O(n). Returns -1 when absent.</summary>
    public static int LinearSearch<T>(T[] items, Func<T, bool> match)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(match);

        for (int i = 0; i < items.Length; i++)
        {
            if (match(items[i]))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Finds a key in sorted data. O(log n). Returns -1 when absent.</summary>
    public static int BinarySearch<T>(T[] sortedItems, T key, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(sortedItems);

        IComparer<T> order = comparer ?? Comparer<T>.Default;
        int low = 0;
        int high = sortedItems.Length - 1;

        while (low <= high)
        {
            int middle = low + ((high - low) / 2);
            int comparison = order.Compare(sortedItems[middle], key);

            if (comparison == 0)
            {
                return middle;
            }

            if (comparison < 0)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return -1;
    }
}
