
/// <summary>
/// Maintains the median of a stream of integers using a Sparse Segment Tree
/// over the fixed value domain [-100000, 100000].
///
/// Each node stores the number of elements within its interval and the indices
/// of its left and right children. Nodes are allocated dynamically in arrays,
/// avoiding individual object allocations.
///
/// Supports adding elements and retrieving the current median without storing
/// the individual elements of the stream.
///
/// AddNum and FindMedian both take O(log U) time, where U is the size of the
/// value domain. Memory usage is O(U) in the worst case, independent of the
/// number of elements added.
/// </summary>
public sealed class MedianFinder
{
    private int root = -1;

    private int[] itemCounts = new int[16];
    private int[] left = new int[16];
    private int[] right = new int[16];

    private int nodeCount;

    public MedianFinder()
    {
        Array.Fill(left, -1);
        Array.Fill(right, -1);
    }

    public void AddNum(int num)
    {
        this.root = IncrementNumCount(this.root, num, -100000, 100000);

        return;

        int IncrementNumCount(int node, int num, int min, int max)
        {
            // Build the node since we do not have it yet
            if (node == -1)
            {
                node = CreateNode();
            }

            // Increment number of items from [min, max] since num is between min and max
            ++itemCounts[node];

            // Leaf
            if (min == max)
            {
                return node;
            }

            int mid = min + (int)(((long)max - min) >> 1);

            // Distribute num either in left or right subtree
            if (num <= mid)
            {
                int child = IncrementNumCount(left[node], num, min, mid);
                left[node] = child;
            }
            else
            {
                int child = IncrementNumCount(right[node], num, mid + 1, max);
                right[node] = child;
            }

            return node;
        }
    }

    public double FindMedian()
    {
        if (this.root == -1)
        {
            throw new InvalidOperationException("No elements have been added.");
        }

        double value2 = FindNumberAfterElementCount(itemCounts[root] >> 1, this.root);

        // Handle the even case in which we have two medians
        if (itemCounts[root] % 2 == 0)
        {
            double value1 = FindNumberAfterElementCount((itemCounts[root] >> 1) - 1, this.root);
            return (value1 + value2) / 2;
        }

        return value2;

        /// <summary>
        /// Finds the element that has exactly <paramref name="count"/> elements preceding it
        /// in the sorted sequence.
        /// </summary>
        /// <param name="count">
        /// The number of elements that must precede the element being searched for (zero-based).
        /// </param>
        /// <returns>The element at the specified position in sorted order.</returns>
        int FindNumberAfterElementCount(int count, int node)
        {
            // A element has count items in front => its index is count + 1 (starting from 1)
            return FindItemByIndex(count + 1, node, -100000, 100000);

            int FindItemByIndex(int index, int node, int min, int max)
            {
                // Stop at leaf level
                if (min == max)
                {
                    return min;
                }

                int mid = min + (int)(((long)max - min) >> 1);

                // Check if in left side we have enough elements to satisfy the condition
                int leftChild = left[node];
                int leftCount = leftChild == -1 ? 0 : itemCounts[leftChild];

                if (index <= leftCount)
                {
                    return FindItemByIndex(index, leftChild, min, mid);
                }

                return FindItemByIndex(index - leftCount, right[node], mid + 1, max);
            }
        }
    }

    private int CreateNode()
    {
        if (nodeCount == itemCounts.Length)
        {
            int newCapacity = itemCounts.Length * 2;

            Array.Resize(ref itemCounts, newCapacity);
            Array.Resize(ref left, newCapacity);
            Array.Resize(ref right, newCapacity);
        }

        int index = nodeCount++;

        left[index] = -1;
        right[index] = -1;

        return index;
    }
}
