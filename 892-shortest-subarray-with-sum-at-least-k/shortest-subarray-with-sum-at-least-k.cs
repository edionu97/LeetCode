
public class Solution
{
    public int ShortestSubarray(int[] nums, int k)
    {
        Pair[] prefix = new Pair[nums.Length + 1];

        // Initialize the prefix sum before processing any elements.
        // Its value is 0 and its associated index is -1.
        prefix[0] = new Pair(-1, 0);

        for (int i = 0; i < nums.Length; ++i)
        {
            // Early stop, shortest window is with the element itself
            if (nums[i] >= k)
            {
                return 1;
            }

            prefix[i + 1] = new Pair(i, prefix[i].Sum + nums[i]);
        }

        /**
         * Now that we have computed the prefix sums, we can calculate the sum of any
         * subarray [i..j] in constant time:
         *
         *     sum(i, j) = prefix[j] - prefix[i - 1]
         *
         * We need to find all contiguous subarrays [i..j] whose sum is at least k.
         * This is equivalent to:
         *
         *     prefix[j] - prefix[i - 1] >= k
         *     <=> prefix[i - 1] <= prefix[j] - k
         *
         * In other words, for each index j, we need to find an index p < j such that:
         *
         *     prefix[p] <= prefix[j] - k
         *
         * Since we want the shortest possible subarray, we should choose the largest
         * possible index p satisfying this condition.
         *
         * We can sort the prefix sums by value and use binary search to determine
         * the range of candidate prefix sums in O(log n). Then, using a Wavelet Tree
         * built over the original indices corresponding to the sorted prefix sums,
         * we can find the maximum valid index p in O(log n).
         *
         * Therefore, the overall time complexity is O(n log n).
         */

        // Sort the prefix array by prefix sums ascending
        Array.Sort(prefix, (a, b) => a.Sum.CompareTo(b.Sum));

        // Create the wavelet tree respecting the shape of the indices associated with the prefix sums
        PrefixPredecessorWaveletTree waveletTree = new(prefix.Select(p => p.Index).ToArray());

        int minSize = int.MaxValue;

        for (int j = 0; j < prefix.Length; ++j)
        {
            // prefix[i - 1] <= prefix[j] - k <=> prefix[p] <= prefix[j] - k <=> prefix[p] <= C
            long c = prefix[j].Sum - k;

            // Try to find p, and if there is no valid value skip to next index
            int p = LastIndexHavingPrefixLessThanOrEqual(c);

            if (p < 0)
            {
                continue;
            }

            // Now we know that all the values from the prefix[0].Sum, ..., prefix[p].Sum are respecting the prefix[p] <= prefix[j] - k
            // But in that interval of indices there can be values that are obtained with items after our current index, so we need to choose the biggest one among those
            // Query in O(log n)
            if (waveletTree.Query(p, prefix[j].Index) is not PrefixPredecessorWaveletTree.ValueFound result)
            {
                continue;
            }

            // We found a window respecting the constraints
            int leftWindowIndex = result.Number + 1;
            int rightWindowIndex = prefix[j].Index;

            // Compute the minimum window size
            minSize = Math.Min(rightWindowIndex - leftWindowIndex + 1, minSize);
        }

        return minSize == int.MaxValue ? -1 : minSize;

        /**
         * Finds the last index in the sorted array whose value is less than or equal to c.
         *
         * Returns -1 if no such element exists.
         *
         * Time complexity: O(log n).
         */
        int LastIndexHavingPrefixLessThanOrEqual(long c)
        {
            int left = 0, right = prefix.Length - 1;

            // Do binary search on the array
            while (left <= right)
            {
                int mid = left + ((right - left) >> 1);

                if (prefix[mid].Sum <= c)
                {
                    left = mid + 1;
                    continue;
                }

                right = mid - 1;
            }

            return right;
        }
    }

    private readonly record struct Pair(int Index, long Sum);

    /// <summary>
    /// A Wavelet Tree specialized for <b>prefix predecessor queries</b>.
    ///
    /// Given a prefix [0, maxRightIndex] and a threshold x, efficiently finds the maximum
    /// value strictly smaller than x within the specified prefix.
    ///
    /// The tree uses stable partitioning to preserve the relative order of elements,
    /// along with prefix rank counts and prefix minimums to navigate the tree
    /// and prune branches that cannot contain a valid predecessor.
    ///
    /// Supports duplicate and negative values.
    ///
    /// <para>
    /// <b>Complexity:</b>
    /// <list type="bullet">
    ///     <item>Construction: O(n log U) time and space.</item>
    ///     <item>Query: O(log U) time.</item>
    /// </list>
    /// </para>
    ///
    /// <para>
    /// Where n is the number of input elements and U is the size of the
    /// inclusive value domain [min, max].
    /// </para>
    /// </summary>
    private sealed class PrefixPredecessorWaveletTree
    {
        private readonly WaveletTreeNode? root;

        /// <summary>
        /// Initializes a Wavelet Tree from the given integer values.
        /// </summary>
        /// <param name="array">The input values; duplicate values are allowed.</param>
        public PrefixPredecessorWaveletTree(int[] array)
        {
            int min = int.MaxValue, max = int.MinValue;

            for (int i = 0; i < array.Length; ++i)
            {
                min = Math.Min(array[i], min);
                max = Math.Max(array[i], max);
            }

            // Build the tree over the actual value domain [min, max].
            this.root = BuildNode(min, max, array);

            return;

            static WaveletTreeNode? BuildNode(int left, int right, int[] array)
            {
                // No elements were routed to this node.
                if (array.Length == 0)
                {
                    return null;
                }

                // A node is a leaf when all values are identical.
                if (left == right)
                {
                    return new WaveletTreeNode
                    {
                        Left = left,
                        Right = right,
                        LeftNode = null,
                        RightNode = null,
                        PrefixRank = [],
                        PrefixMinimums = array,
                    };
                }

                // Split [left, right] at mid: values <= mid go left; the rest go right.
                // Prefix arrays track left-child counts and minimum values for [0..i].
                int[] prefixRank = new int[array.Length];
                int[] prefixMinimums = new int[array.Length];

                // Calculate the midpoint of the current value interval.
                int mid = left + (int)(((long)right - left) >> 1);

                // First pass: count the elements routed to the left partition.
                int leftCount = 0;

                for (int i = 0; i < array.Length; ++i)
                {
                    if (array[i] <= mid)
                    {
                        leftCount++;
                    }
                }

                int rightCount = array.Length - leftCount;

                // Allocate partitions using their exact sizes.
                int[] leftPartition = new int[leftCount];
                int[] rightPartition = new int[rightCount];

                int leftIndex = 0, rightIndex = 0;

                // Second pass: populate the partitions and build prefix information.
                for (int i = 0; i < array.Length; ++i)
                {
                    bool isInFirstHalf = array[i] <= mid;

                    if (i > 0)
                    {
                        prefixMinimums[i] = Math.Min(array[i], prefixMinimums[i - 1]);
                        prefixRank[i] = prefixRank[i - 1] + (isInFirstHalf ? 1 : 0);
                    }
                    else
                    {
                        prefixMinimums[i] = array[i];
                        prefixRank[i] = isInFirstHalf ? 1 : 0;
                    }

                    if (isInFirstHalf)
                    {
                        leftPartition[leftIndex++] = array[i];
                    }
                    else
                    {
                        rightPartition[rightIndex++] = array[i];
                    }
                }

                return new WaveletTreeNode
                {
                    Left = left,
                    Right = right,
                    LeftNode = BuildNode(left, mid, leftPartition),
                    RightNode = BuildNode(mid + 1, right, rightPartition),
                    PrefixMinimums = prefixMinimums,
                    PrefixRank = prefixRank,
                };
            }
        }

        /// <summary>
        /// Finds the maximum value in the prefix [0, maxRightIndex] that is strictly smaller than x.
        /// </summary>
        /// <param name="p">Inclusive upper bound of the prefix being queried.</param>
        /// <param name="x">Exclusive upper bound for the candidate value.</param>
        /// <returns>
        /// The maximum value in [0, maxRightIndex] that is smaller than x,
        /// or -1 if no such value exists.
        /// </returns>
        public QueryResult Query(int p, int x)
        {
            WaveletTreeNode? node = Query(this.root, p);

            return node is null ? new NoValueFound() : new ValueFound(node.Left);

            /*
             * Helper function used to recursively query the tree.
             * In query we also try to report to interval of indices [0, maxRightIndex] having maxRightIndex + 1 elements.
             */
            WaveletTreeNode? Query(WaveletTreeNode? node, int maxRightIndex)
            {
                // No valid prefix positions or no node to search.
                if (maxRightIndex < 0 || node is null)
                {
                    return null;
                }

                // A leaf represents a single distinct value therefore all elements in the leaf have that value.
                // Return the leaf only if its value is strictly smaller than x.
                if (node.LeftNode is null && node.RightNode is null)
                {
                    return node.Left < x ? node : null;
                }

                // Split the current value interval into: [left, mid] for the left child and [mid + 1, right] for the right child.
                int left = node.Left, right = node.Right;
                int mid = left + (int)(((long)right - left) >> 1);

                // Count how many elements from the current prefix [0..maxRightIndex] have been routed to the left child.
                // Count all remaining elements from the prefix that have been routed to the right child.
                int currentlyInFirstHalfFromPrefix = node.PrefixRank[maxRightIndex];
                int remainingInSecondHalfFromPrefix = maxRightIndex + 1 - currentlyInFirstHalfFromPrefix;

                // Try the right child first because it represents greater values.
                // The interval check ensures that the right child's value domain can contain values smaller than x.
                if (node.RightNode?.Left < x && remainingInSecondHalfFromPrefix > 0)
                {
                    // Map the number of elements routed to the right child to the inclusive upper bound of its corresponding prefix.
                    int newP = remainingInSecondHalfFromPrefix - 1;

                    // Check whether the corresponding prefix in the right child contains at least one actual value smaller than x.
                    if (node.RightNode.PrefixMinimums[newP] < x)
                    {
                        return Query(node.RightNode, newP);
                    }
                }

                // If no valid candidate was found in the right child, continue searching the left child using its corresponding prefix.
                return Query(node.LeftNode, currentlyInFirstHalfFromPrefix - 1);
            }
        }

        /// <summary>
        /// Represents a node in the Wavelet Tree.
        /// Each node stores its represented value interval, prefix information,
        /// and references to its left and right children.
        /// </summary>
        private sealed record WaveletTreeNode
        {
            /// <summary>
            /// Minimum value represented by this node.
            /// </summary>
            public required int Left { get; init; }

            /// <summary>
            /// Maximum value represented by this node.
            /// </summary>
            public required int Right { get; init; }

            /// <summary>
            /// Stores the minimum value within each prefix [0..i] of the sequence represented by this node.
            /// </summary>
            public required int[] PrefixMinimums { get; init; }

            /// <summary>
            /// Stores the number of elements routed to the left child within each prefix [0..i] of the current node's sequence.
            /// </summary>
            public required int[] PrefixRank { get; init; }

            /// <summary>
            /// Child representing values in [Left, mid].
            /// </summary>
            public WaveletTreeNode? LeftNode { get; init; }

            /// <summary>
            /// Child representing values in [mid + 1, Right].
            /// </summary>
            public WaveletTreeNode? RightNode { get; init; }
        }

        public abstract record QueryResult;

        public sealed record ValueFound(int Number) : QueryResult;

        public sealed record NoValueFound : QueryResult;
    }
}
