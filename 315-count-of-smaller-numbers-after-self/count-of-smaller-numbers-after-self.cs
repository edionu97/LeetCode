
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
            result[nums.Length - 1 - i] =
                waveletTree.Query(i, nums[nums.Length - 1 - i]);
        }

        return result;
    }
}

/// <summary>
/// A Wavelet Tree specialized for prefix count-less-than queries.
/// Uses stable partitioning and shared bitset storage.
/// </summary>
internal sealed class PrefixCountLessThanWaveletTree
{
    private readonly int rootIdx = -1;

    private readonly BitSetStorage bitSetStorage = new();

    private WaveletTreeNode[] nodes = [];

    private int nodeCount;

    public PrefixCountLessThanWaveletTree(int[] array)
    {
        if (array.Length == 0)
        {
            return;
        }

        int min = int.MaxValue;
        int max = int.MinValue;

        foreach (int value in array)
        {
            min = Math.Min(value, min);
            max = Math.Max(value, max);
        }

        int[] buffer = ArrayPool<int>.Shared.Rent(array.Length);

        try
        {
            rootIdx = BuildWaveletTree(
                min,
                max,
                array,
                buffer,
                0,
                array.Length);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(buffer);
        }

        int BuildWaveletTree(
            int domainMin,
            int domainMax,
            int[] source,
            int[] destination,
            int start,
            int count)
        {
            if (count == 0 || domainMin > domainMax)
            {
                return -1;
            }

            // Leaf node.
            if (domainMin == domainMax)
            {
                int index = BuildNewNode();

                nodes[index] = new WaveletTreeNode
                {
                    DomainMin = domainMin,
                    DomainMax = domainMin,
                    LeftChild = -1,
                    RightChild = -1,
                    LeftRoutingBits = default
                };

                return index;
            }

            // Split domain into [domainMin, mid - 1] and [mid, domainMax].
            int mid = domainMin +
                (int)(((long)domainMax - domainMin + 1) >> 1);

            int leftSize = 0;

            for (int i = start, end = start + count; i < end; ++i)
            {
                if (source[i] < mid)
                {
                    ++leftSize;
                }
            }

            int rightSize = count - leftSize;

            BitSetBuilder setBuilder = BitSetBuilder.Initialize(count);

            // Stable partition and routing bitset construction.
            for (
                int i = start,
                leftIdx = start,
                rightIdx = start + leftSize;
                i < start + count;
                ++i)
            {
                int value = source[i];

                if (value >= mid)
                {
                    destination[rightIdx++] = value;
                    continue;
                }

                setBuilder.Set(i - start);
                destination[leftIdx++] = value;
            }

            // Append this node's bitset to the shared storage.
            BitSet partitionSet = setBuilder.BuildAndReset(bitSetStorage);

            int currentNodeIndex = BuildNewNode();

            // Alternate source and destination buffers.
            int leftNodeIndex = BuildWaveletTree(
                domainMin,
                mid - 1,
                destination,
                source,
                start,
                leftSize);

            int rightNodeIndex = BuildWaveletTree(
                mid,
                domainMax,
                destination,
                source,
                start + leftSize,
                rightSize);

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

        int BuildNewNode()
        {
            if (nodeCount >= nodes.Length)
            {
                Array.Resize(
                    ref nodes,
                    1 + 2 * nodes.Length);
            }

            return nodeCount++;
        }
    }

    /// <summary>
    /// Counts elements strictly smaller than x in the inclusive prefix [0, index].
    /// </summary>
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

            if (x <= node.DomainMin)
            {
                return 0;
            }

            if (x > node.DomainMax)
            {
                return p + 1;
            }

            if (node.IsLeaf)
            {
                return p + 1;
            }

            int mid = node.DomainMin +
                (int)(((long)node.DomainMax - node.DomainMin + 1) >> 1);

            int prefixItemsInLeft =
                node.LeftRoutingBits.CountSetBitsTo(p);

            int prefixItemsInRight =
                p + 1 - prefixItemsInLeft;

            if (x >= mid && prefixItemsInRight > 0)
            {
                return prefixItemsInLeft +
                    CountLessThan(
                        prefixItemsInRight - 1,
                        node.RightChild);
            }

            return CountLessThan(
                prefixItemsInLeft - 1,
                node.LeftChild);
        }
    }

    private readonly struct WaveletTreeNode
    {
        public bool IsLeaf =>
            LeftChild == -1 &&
            RightChild == -1 &&
            DomainMax == DomainMin;

        required public int DomainMin { get; init; }

        required public int DomainMax { get; init; }

        required public int LeftChild { get; init; }

        required public int RightChild { get; init; }

        required public BitSet LeftRoutingBits { get; init; }
    }
}

/// <summary>
/// Shared storage for all Wavelet Tree bitsets.
/// All bitset chunks and prefix counts are stored in two contiguous arrays.
/// </summary>
internal sealed class BitSetStorage
{
    private ulong[] chunks = [];

    private int[] prefixChunkCounts = [];

    private int chunksCount;

    private int prefixCountsCount;

    internal bool GetBit(int chunkIndex, int bitOffset)
    {
        return (chunks[chunkIndex] & (1UL << bitOffset)) != 0;
    }

    internal BitSetBuilder.BitSet Append(
        ulong[] source,
        int chunkCount)
    {
        EnsureCapacity(
            chunksCount + chunkCount,
            prefixCountsCount + chunkCount);

        int chunksOffset = chunksCount;
        int prefixOffset = prefixCountsCount;

        int totalCount = 0;

        for (int i = 0; i < chunkCount; ++i)
        {
            ulong chunk = source[i];

            chunks[chunksOffset + i] = chunk;

            totalCount += BitOperations.PopCount(chunk);

            prefixChunkCounts[prefixOffset + i] = totalCount;
        }

        chunksCount += chunkCount;
        prefixCountsCount += chunkCount;

        return new BitSetBuilder.BitSet(
            this,
            chunksOffset,
            prefixOffset,
            chunkCount);
    }

    internal int CountSetBitsTo(
        int chunksOffset,
        int prefixOffset,
        int chunkIdx,
        int bitOffset)
    {
        ulong mask = bitOffset == 63
            ? 0UL
            : ulong.MaxValue << (bitOffset + 1);

        return prefixChunkCounts[prefixOffset + chunkIdx] -
            BitOperations.PopCount(
                chunks[chunksOffset + chunkIdx] & mask);
    }

    private void EnsureCapacity(
        int requiredChunks,
        int requiredPrefixCounts)
    {
        if (requiredChunks > chunks.Length)
        {
            int newCapacity = Math.Max(
                requiredChunks,
                Math.Max(16, chunks.Length * 2));

            Array.Resize(ref chunks, newCapacity);
        }

        if (requiredPrefixCounts > prefixChunkCounts.Length)
        {
            int newCapacity = Math.Max(
                requiredPrefixCounts,
                Math.Max(16, prefixChunkCounts.Length * 2));

            Array.Resize(ref prefixChunkCounts, newCapacity);
        }
    }
}

/// <summary>
/// Reusable builder for immutable bitsets.
/// Uses a reusable temporary buffer instead of allocating a new array per node.
/// </summary>
public sealed class BitSetBuilder
{
    private static readonly Lazy<BitSetBuilder> InstanceBuilder =
        new(() => new BitSetBuilder());

    private const int CHUNK_SIZE = 64;

    private ulong[] chunks = [];

    private int activeChunkCount;

    private BitSetBuilder()
    {
    }

    public static BitSetBuilder Initialize(int initialCapacityInBits = 0)
    {
        BitSetBuilder builder = InstanceBuilder.Value;

        int requiredChunks =
            (initialCapacityInBits + CHUNK_SIZE - 1) / CHUNK_SIZE;

        builder.EnsureCapacity(requiredChunks);

        if (requiredChunks > 0)
        {
            Array.Clear(builder.chunks, 0, requiredChunks);
        }

        builder.activeChunkCount = requiredChunks;

        return builder;
    }

    public BitSetBuilder Set(int index)
    {
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        int chunkIdx = index >> 6;
        int bitIdx = index & 63;

        if (chunkIdx >= activeChunkCount)
        {
            EnsureCapacity(chunkIdx + 1);

            Array.Clear(
                chunks,
                activeChunkCount,
                chunkIdx + 1 - activeChunkCount);

            activeChunkCount = chunkIdx + 1;
        }

        chunks[chunkIdx] |= 1UL << bitIdx;

        return this;
    }

    internal BitSet BuildAndReset(BitSetStorage storage)
    {
        ArgumentNullException.ThrowIfNull(storage);

        if (activeChunkCount == 0)
        {
            throw new InvalidOperationException(
                "The builder has no allocated chunks.");
        }

        BitSet result = storage.Append(
            chunks,
            activeChunkCount);

        activeChunkCount = 0;

        return result;
    }

    private void EnsureCapacity(int requiredChunks)
    {
        if (requiredChunks <= chunks.Length)
        {
            return;
        }

        int newCapacity = Math.Max(
            requiredChunks,
            Math.Max(16, chunks.Length * 2));

        Array.Resize(ref chunks, newCapacity);
    }

    /// <summary>
    /// Immutable bitset backed by the shared BitSetStorage.
    /// </summary>
    public readonly struct BitSet
    {
        private readonly BitSetStorage storage;

        private readonly int chunksOffset;

        private readonly int prefixOffset;

        private readonly int chunkCount;

        public int Capacity { get; }

        internal BitSet(
            BitSetStorage storage,
            int chunksOffset,
            int prefixOffset,
            int chunkCount)
        {
            this.storage = storage;
            this.chunksOffset = chunksOffset;
            this.prefixOffset = prefixOffset;
            this.chunkCount = chunkCount;

            Capacity = chunkCount * CHUNK_SIZE;
        }

        public bool this[int index]
        {
            get
            {
                if ((uint)index >= (uint)Capacity)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(index),
                        index,
                        $"Index exceeds the bitset capacity of {Capacity} bits.");
                }

                int chunkIdx = index >> 6;
                int bitIdx = index & 63;

                return storage.GetBit(
                    chunksOffset + chunkIdx,
                    bitIdx);
            }
        }

        public int CountSetBitsTo(int index)
        {
            if ((uint)index >= (uint)Capacity)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(index),
                    index,
                    $"Index exceeds the bitset capacity of {Capacity} bits.");
            }

            int chunkIdx = index >> 6;
            int bitOffset = index & 63;

            return storage.CountSetBitsTo(
                chunksOffset,
                prefixOffset,
                chunkIdx,
                bitOffset);
        }
    }
}
