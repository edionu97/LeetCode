using System.Buffers;
using System.Numerics;
using static BitSetBuilder;

public class Solution 
{
    public IList<int> CountSmaller(int[] nums) 
    {
        int[] reversed = [.. nums];
        Array.Reverse(reversed);

        PrefixCountLessThanWaveletTree waveletTree = new(reversed);

        int[] result = new int[nums.Length];

        for (int i = 0; i < reversed.Length; ++i)
        {
            result[nums.Length - 1 - i] = waveletTree.Query(i, reversed[i]);
        }

        return result;
    }
}

/// <summary>
/// <para>
/// A memory-optimized Wavelet Tree specialized for <b>prefix count-less-than queries</b>.
/// </para>
/// <para>
/// Given a prefix [0, maxRightIndex] and a threshold x, efficiently counts the number
/// of elements strictly smaller than x within the specified prefix.
/// </para>
/// <para>
/// Uses stable partitioning to preserve the relative order of elements and compact
/// bitvectors to track how elements are routed between child nodes.
/// Temporary partitioning buffers are rented from <see cref="ArrayPool{T}"/>
/// to reduce memory allocations.
/// </para>
/// <para>
/// Supports duplicate and negative values.
/// </para>
/// <para>
/// <b>Complexity:</b>
/// </para>
/// <list type="bullet">
///     <item>Construction: O(n log U) time and space.</item>
///     <item>Query: O(log U) time.</item>
/// </list>
/// <para>
/// Where n is the number of input elements and U is the size of the
/// inclusive value domain [min, max].
/// </para>
/// </summary>
internal sealed class PrefixCountLessThanWaveletTree
{
    private readonly int rootIdx = -1;

    private WaveletTreeNode[] nodes = [];

    private int nodeCount = 0;

    /// <summary>
    /// Initializes a memory-optimized Wavelet Tree from the specified array.
    /// Determines the value domain from the input elements and recursively builds
    /// the tree using stable partitioning and compact bitvectors.
    /// </summary>
    /// <param name="array">The input array used to construct the Wavelet Tree.</param>
    public PrefixCountLessThanWaveletTree(int[] array)
    {
        int min = int.MaxValue, max = int.MinValue;

        foreach (int value in array)
        {
            min = Math.Min(value, min);
            max = Math.Max(value, max);
        }

        rootIdx = BuildWaveletTree(min, max, array, array.Length);

        return;

        /**
         * Builds the wavelet tree recursively, returning the index of the root node.
         */
        int BuildWaveletTree(int domainMin, int domainMax, int[] nums, int count)
        {
            // Empty array case, or incorect interval
            if (count == 0 || domainMin > domainMax)
            {
                return -1;
            }

            // Leaf case
            if (domainMin == domainMax)
            {
                int index = BuildNewNode();

                nodes[index] = new WaveletTreeNode
                {
                    DomainMin = domainMin,
                    DomainMax = domainMin,
                    LeftChild = -1,
                    RightChild = -1,
                    LeftRoutingBits = default,
                };

                return index;
            }

            // Split the domain into [domainMin, mid - 1] and [mid, domainMax] and round mid up when the range length is odd.
            int mid = domainMin + (int)(((long)domainMax - domainMin + 1) >> 1);

            // Build the routing bitset and partition the input in a single pass.
            BitSetBuilder setBuilder = BitSetBuilder.Initialize(count);

            int[] left = ArrayPool<int>.Shared.Rent(count);
            int[] right = ArrayPool<int>.Shared.Rent(count);

            int leftSize = 0;
            int rightSize = 0;

            try
            {
                for (int i = 0; i < count; ++i)
                {
                    if (nums[i] >= mid)
                    {
                        right[rightSize++] = nums[i];
                        continue;
                    }

                    setBuilder.Set(i);
                    left[leftSize++] = nums[i];
                }

                BitSet partitionSet = setBuilder.BuildAndReset();

                // Create index for current node
                int currentNodeIndex = BuildNewNode();

                // Create index for left and right nodes
                int leftNodeIndex = BuildWaveletTree(domainMin, mid - 1, left, leftSize);
                int rightNodeIndex = BuildWaveletTree(mid, domainMax, right, rightSize);

                nodes[currentNodeIndex] = new WaveletTreeNode
                {
                    LeftChild = leftNodeIndex,
                    RightChild = rightNodeIndex,
                    DomainMin = domainMin,
                    DomainMax = domainMax,
                    LeftRoutingBits = partitionSet
                };

                return currentNodeIndex;
            }
            finally
            {
                ArrayPool<int>.Shared.Return(left);
                ArrayPool<int>.Shared.Return(right);
            }

            /**
             * Create a bitset with the following rule set[i] = 1 if nums[i] < mid, or 0 otherwise
             */
            static BitSet CreatePartionBitSet(int mid, int[] nums, int count)
            {
                BitSetBuilder setBuilder = BitSetBuilder.Initialize(count);

                for (int i = 0; i < count; ++i)
                {
                    if (nums[i] >= mid)
                    {
                        continue;
                    }

                    setBuilder.Set(i);
                }

                return setBuilder.BuildAndReset();
            }

            int BuildNewNode()
            {
                if (nodeCount >= nodes.Length)
                {
                    Array.Resize(ref nodes, 1 + 2 * nodes.Length);
                }

                return nodeCount++;
            }
        }
    }

    /// <summary>
    /// Counts the number of elements strictly smaller than <paramref name="x"/>
    /// within the prefix [0, <paramref name="index"/>] of the original input array.
    ///
    /// Uses bitvector rank queries to map the prefix through the tree and recursively
    /// explores only the relevant value-domain branches.
    ///
    /// <para>
    /// <b>Complexity:</b> O(log U) time.
    /// </para>
    /// </summary>
    /// <param name="index">The inclusive right boundary of the prefix to query.</param>
    /// <param name="x">The exclusive upper threshold.</param>
    /// <returns>The number of elements strictly smaller than <paramref name="x"/> within the specified prefix.</returns>
    public int Query(int index, int x)
    {
        return CountLessThan(index, rootIdx);

        int CountLessThan(int p, int nodeIdx)
        {
            if (nodeIdx == -1 || p < 0)
            {
                return 0;
            }

            ref WaveletTreeNode node = ref nodes[nodeIdx];

            // At a leaf, count all prefix elements if its value satisfies the constraint (p + 1 accounts for duplicates)
            if (node.IsLeaf)
            {
                return node.DomainMax < x ? (p + 1) : 0;
            }

            // Split the domain into [min, mid - 1] and [mid, max] and round mid up when the range length is odd.
            int mid = node.DomainMin + (int)(((long)node.DomainMax - node.DomainMin + 1) >> 1);

            // Count elements routed left within prefix [0, p] (inclusive)l; the prefix contains p + 1 elements.
            int prefixItemsInLeft = node.LeftRoutingBits.CountSetBitsTo(p), prefixItemsInRight = p + 1 - prefixItemsInLeft;

            if (x >= mid && prefixItemsInRight > 0)
            {
                // All elements in the left prefix are guaranteed to be less than x.
                return prefixItemsInLeft + CountLessThan(prefixItemsInRight - 1, node.RightChild);
            }

            return CountLessThan(prefixItemsInLeft - 1, node.LeftChild);
        }
    }

    private readonly struct WaveletTreeNode
    {
        /// <summary>
        /// Gets a value indicating whether the node is a leaf.
        /// </summary>
        public bool IsLeaf => LeftChild == -1 && RightChild == -1 && DomainMax == DomainMin;

        /// <summary>
        /// Minimum value of the numeric domain represented by this node.
        /// </summary>
        required public int DomainMin { get; init; }

        /// <summary>
        /// Maximum value of the numeric domain represented by this node.
        /// </summary>
        required public int DomainMax { get; init; }

        /// <summary>
        /// Index of the left child node, or -1 if no left child exists.
        /// </summary>
        required public int LeftChild { get; init; }

        /// <summary>
        /// Index of the right child node, or -1 if no right child exists.
        /// </summary>
        required public int RightChild { get; init; }

        /// <summary>
        /// Bitvector where bit i is set if the i-th element is routed to the left child.
        /// </summary>
        required public BitSet LeftRoutingBits { get; init; }
    }
}

/// <summary>
/// Builds an <see cref="BitSet"/> by setting individual bits.
/// Transfers ownership of its internal storage to the resulting bitset
/// when <see cref="BuildAndReset"/> is called.
/// </summary>
/// <remarks>
/// This builder exposes a shared, reusable singleton instance through <see cref="Initialize"/>.
/// It maintains mutable internal state and is not thread-safe.
/// Call <see cref="BuildAndReset"/> to complete a build operation and reset
/// the builder for subsequent use.
/// </remarks>
public sealed class BitSetBuilder
{
    private readonly static Lazy<BitSetBuilder> InstanceBuilder = new(() => new BitSetBuilder());

    private const int CHUNK_SIZE = 8 * sizeof(ulong);

    private ulong[]? chunks = null;

    private BitSetBuilder()
    {
    }

    /// <summary>
    /// Gets the shared, reusable bitset builder instance and optionally preallocates
    /// its internal storage for the specified initial bit capacity.
    /// </summary>
    /// <param name="initialCapacityInBits">
    /// The initial capacity in bits. The internal storage is allocated in 64-bit chunks.
    /// If zero, the builder uses dynamic allocation as bits are set.
    /// </param>
    /// <returns>The shared bitset builder instance.</returns>
    /// <remarks>
    /// Calling this method with a positive capacity replaces the builder's current
    /// internal storage. Any previously set bits that have not been built are discarded.
    /// The builder automatically increases its capacity if a bit is set outside
    /// the initially allocated range.
    ///
    /// The returned instance is shared and is not thread-safe.
    /// </remarks>
    public static BitSetBuilder Initialize(int initialCapacityInBits = 0)
    {
        if (initialCapacityInBits > 0)
        {
            // If we say 64 bits we need only one chunk [0, 63]
            int initialChunksNo = (initialCapacityInBits - 1) / CHUNK_SIZE + 1;
            InstanceBuilder.Value.chunks = new ulong[initialChunksNo];
        }

        return InstanceBuilder.Value;
    }

    /// <summary>
    /// Sets the bit at the specified index.
    /// If the internal storage is insufficient, its capacity is increased automatically.
    /// </summary>
    /// <param name="index">Zero-based index of the bit to set.</param>
    /// <returns>The current builder instance, allowing method chaining.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="index"/> is negative.
    /// </exception>
    /// <remarks>
    /// Setting a bit that is already set has no additional effect.
    ///
    /// Time complexity: O(1) amortized, O(C) when the internal array needs resizing,
    /// where C is the current number of allocated chunks.
    /// </remarks>
    public BitSetBuilder Set(int index)
    {
        int chunkIdx = index / CHUNK_SIZE, bitIdx = index % CHUNK_SIZE;

        // Handle the case when there are no chunks or we need to increase the chunks size
        if (chunks is null || chunks.Length <= chunkIdx)
        {
            Array.Resize(ref chunks, 1 + Math.Max(2 * (chunks?.Length ?? 0), chunkIdx));
        }

        chunks[chunkIdx] |= 1ul << bitIdx;
        return this;
    }

    /// <summary>
    /// Builds an <see cref="BitSet"/> from the bits currently stored by this builder,
    /// transfers ownership of the internal storage to the resulting bitset,
    /// and resets the builder for subsequent use.
    /// </summary>
    /// <returns>An immutable bitset containing all bits set before the reset.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the builder has no allocated storage.
    /// This occurs when no bits have been set since its creation or last reset,
    /// and no initial capacity has been allocated.
    /// </exception>
    /// <remarks>
    /// The internal chunks array is not copied. Ownership is transferred to the resulting
    /// immutable bitset, and the builder's internal storage reference is reset to null.
    ///
    /// The builder can be reused immediately after this operation.
    ///
    /// Let C be the number of allocated chunks.
    /// Time complexity: O(C), for calculating the prefix population counts.
    /// Space complexity: O(C), for allocating the prefix population count array.
    /// </remarks>
    public BitSet BuildAndReset()
    {
        ArgumentNullException.ThrowIfNull(chunks, nameof(chunks));

        // Compute prefix population counts for each chunk 
        int[] prefixChunkBitCount = new int[chunks.Length];
        for (int i = 0, totalCount = 0; i < chunks.Length; ++i)
        {
            totalCount += BitOperations.PopCount(chunks[i]);
            prefixChunkBitCount[i] += totalCount;
        }

        // Remove ownership from builder to chunks
        ulong[] bitChunks = chunks;

        chunks = null;

        return new BitSet(bitChunks, prefixChunkBitCount);
    }

    /// <summary>
    /// Represents an immutable bitset backed by 64-bit chunks.
    /// Supports constant-time bit access and prefix population count queries.
    /// </summary>
    /// <remarks>
    /// The bitset stores its data in an array of 64-bit unsigned integers.
    /// A separate prefix population count array stores the cumulative number
    /// of set bits up to and including each chunk.
    ///
    /// The bitset does not expose operations that modify its contents.
    /// Its internal storage is exclusively owned by the instance.
    /// </remarks>
    public readonly struct BitSet
    {
        private readonly ulong[] chunks;
        private readonly int[] prefixChunkCount;

        /// <summary>
        /// Gets the total number of bits that can be stored in the bitset.
        /// </summary>
        /// <value>
        /// The number of allocated 64-bit chunks multiplied by 64.
        /// Valid bit indices range from zero to <c>Capacity - 1</c>.
        /// </value>
        public int Capacity { get; }

        internal BitSet(ulong[] chunks, int[] prefixChunkCount)
        {
            this.chunks = chunks;
            this.prefixChunkCount = prefixChunkCount;
            Capacity = chunks.Length * CHUNK_SIZE;
        }

        /// <summary>
        /// Gets the value of the bit at the specified index.
        /// </summary>
        /// <param name="index">Zero-based index of the bit to retrieve.</param>
        /// <returns>
        /// <see langword="true"/> if the bit is set;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="index"/> is negative or greater than
        /// or equal to <see cref="Capacity"/>.
        /// </exception>
        /// <remarks>
        /// Time complexity: O(1).
        /// </remarks>
        public bool this[int index]
        {
            get
            {
                if (index >= Capacity)
                {
                    throw new ArgumentOutOfRangeException(nameof(index), index, $"Index exceeds the bitset capacity of {Capacity} bits.");
                }

                int chunkIdx = index / CHUNK_SIZE, bitIdx = index % CHUNK_SIZE;
                return (chunks[chunkIdx] & (1ul << bitIdx)) != 0;
            }
        }

        /// <summary>
        /// Counts the number of set bits from index zero through the specified index,
        /// inclusive.
        /// </summary>
        /// <param name="index">Inclusive end index of the prefix to query.</param>
        /// <returns>
        /// The number of set bits in the range [0, <paramref name="index"/>].
        /// </returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="index"/> is negative or greater than
        /// or equal to <see cref="Capacity"/>.
        /// </exception>
        /// <remarks>
        /// Uses the precomputed prefix population counts and
        /// <see cref="BitOperations.PopCount(ulong)"/> to calculate the result.
        ///
        /// Time complexity: O(1).
        /// </remarks>
        public int CountSetBitsTo(int index)
        {
            if (index >= Capacity)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Index exceeds the bitset capacity of {Capacity} bits.");
            }

            int chunkIdx = index / CHUNK_SIZE, bitIdx = index % CHUNK_SIZE;

            // Compute the mask to target bits from [63, ..., prefixEndIndex + 1]
            // From all the bits till current prefixIndex totalCount number of ones and remove those that are after the index from coresponding chunk
            ulong mask = ulong.MaxValue - (bitIdx == 63 ? ulong.MaxValue : ((1ul << (bitIdx + 1)) - 1));
            return prefixChunkCount[chunkIdx] - BitOperations.PopCount(chunks[chunkIdx] & mask);
        }
    }
}