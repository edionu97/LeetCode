
using System.Numerics;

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
    /// A Wavelet Tree specialized for prefix predecessor queries.
    /// </summary>
    private sealed class PrefixPredecessorWaveletTree
    {
        private readonly WaveletTreeNode? root;

        public PrefixPredecessorWaveletTree(int[] array)
        {
            int min = int.MaxValue, max = int.MinValue;

            for (int i = 0; i < array.Length; ++i)
            {
                min = Math.Min(array[i], min);
                max = Math.Max(array[i], max);
            }

            this.root = BuildNode(min, max, array);

            return;

            static WaveletTreeNode? BuildNode(int left, int right, int[] array)
            {
                if (array.Length == 0)
                {
                    return null;
                }

                if (left == right)
                {
                    return new WaveletTreeNode
                    {
                        Left = left,
                        Right = right,
                        LeftNode = null,
                        RightNode = null,
                        PrefixRank = new RankBitVector(0),
                        PrefixMinimums = array,
                    };
                }

                int[] prefixMinimums = new int[array.Length];
                RankBitVector prefixRank = new(array.Length);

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

                // Second pass: populate partitions and build prefix information.
                for (int i = 0; i < array.Length; ++i)
                {
                    bool isInFirstHalf = array[i] <= mid;

                    if (i > 0)
                    {
                        prefixMinimums[i] = Math.Min(array[i], prefixMinimums[i - 1]);
                    }
                    else
                    {
                        prefixMinimums[i] = array[i];
                    }

                    if (isInFirstHalf)
                    {
                        prefixRank.Set(i);
                        leftPartition[leftIndex++] = array[i];
                    }
                    else
                    {
                        rightPartition[rightIndex++] = array[i];
                    }
                }

                // Build rank support after all bits have been set.
                prefixRank.Build();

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

        public QueryResult Query(int p, int x)
        {
            WaveletTreeNode? node = Query(this.root, p);

            return node is null ? new NoValueFound() : new ValueFound(node.Left);

            WaveletTreeNode? Query(WaveletTreeNode? node, int maxRightIndex)
            {
                if (maxRightIndex < 0 || node is null)
                {
                    return null;
                }

                if (node.LeftNode is null && node.RightNode is null)
                {
                    return node.Left < x ? node : null;
                }

                int left = node.Left, right = node.Right;
                int mid = left + (int)(((long)right - left) >> 1);

                // Count elements routed to the left and right children.
                int currentlyInFirstHalfFromPrefix =
                    node.PrefixRank.Rank1(maxRightIndex);

                int remainingInSecondHalfFromPrefix =
                    maxRightIndex + 1 - currentlyInFirstHalfFromPrefix;

                // Try the right child first because it represents greater values.
                if (node.RightNode?.Left < x && remainingInSecondHalfFromPrefix > 0)
                {
                    int newP = remainingInSecondHalfFromPrefix - 1;

                    if (node.RightNode.PrefixMinimums[newP] < x)
                    {
                        return Query(node.RightNode, newP);
                    }
                }

                return Query(node.LeftNode, currentlyInFirstHalfFromPrefix - 1);
            }
        }

        private sealed record WaveletTreeNode
        {
            public required int Left { get; init; }

            public required int Right { get; init; }

            public required int[] PrefixMinimums { get; init; }

            public required RankBitVector PrefixRank { get; init; }

            public WaveletTreeNode? LeftNode { get; init; }

            public WaveletTreeNode? RightNode { get; init; }
        }

        public abstract record QueryResult;

        public sealed record ValueFound(int Number) : QueryResult;

        public sealed record NoValueFound : QueryResult;
    }
}

public sealed class RankBitVector
{
    private const int BitsPerWordShift = 6;
    private const int BitsPerWordMask = 63;

    private readonly ulong[] bits;
    private readonly int[] prefixOnes;

    public int Length { get; }

    public RankBitVector(int length)
    {
        if (length < 0)
            throw new ArgumentOutOfRangeException(nameof(length));

        Length = length;

        int wordCount = (int)(((long)length + 63) >> BitsPerWordShift);

        bits = new ulong[wordCount];
        prefixOnes = new int[wordCount + 1];
    }

    public void Set(int index)
    {
        if ((uint)index >= (uint)Length)
            throw new ArgumentOutOfRangeException(nameof(index));

        int wordIndex = index >> BitsPerWordShift;
        int bitIndex = index & BitsPerWordMask;

        bits[wordIndex] |= 1UL << bitIndex;
    }

    public void Build()
    {
        for (int i = 0; i < bits.Length; ++i)
        {
            prefixOnes[i + 1] =
                prefixOnes[i] + BitOperations.PopCount(bits[i]);
        }
    }

    public int Rank1(int index)
    {
        if (index < 0)
            return 0;

        if (index >= Length)
            throw new ArgumentOutOfRangeException(nameof(index));

        int wordIndex = index >> BitsPerWordShift;
        int bitIndex = index & BitsPerWordMask;

        ulong mask = (1UL << bitIndex) - 1;
        mask |= 1UL << bitIndex;

        return prefixOnes[wordIndex] +
               BitOperations.PopCount(bits[wordIndex] & mask);
    }

    public int Rank0(int index)
    {
        if (index < 0)
            return 0;

        if (index >= Length)
            throw new ArgumentOutOfRangeException(nameof(index));

        return index + 1 - Rank1(index);
    }
}
