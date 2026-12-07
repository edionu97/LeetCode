using System.Runtime.InteropServices;

public class Solution 
{
    public IList<int> CountSmaller(int[] nums)
    {
        // Use coordinate compression to map arbitrary values to a dense range of positive indexes.
        Dictionary<int, int> compressedCoordinates = [];

        // Sort the array and assign a unique compressed coordinate to each distinct value.
        int[] buffer = (int[])nums.Clone();
        Array.Sort(buffer);
        
        for (int i = 0; i < buffer.Length; ++i)
        {
            ref int value = ref CollectionsMarshal.GetValueRefOrAddDefault(compressedCoordinates, buffer[i], out bool isSet);
            if(isSet)
            {
                continue;
            }

            value = compressedCoordinates.Count;
        }

        FenwickTree<int> fenwickTree = new(compressedCoordinates.Count, (a, b) => a + b, 0);

        // Process the array from right to left.
        // Query how many previously inserted values have a compressed coordinate strictly smaller than the current value's coordinate.
        // Then insert the current value into the Fenwick Tree.
        for (int i = nums.Length - 1; i >= 0; --i)
        {
            buffer[i] = fenwickTree.Query(compressedCoordinates[nums[i]] - 1);

            fenwickTree.Update(compressedCoordinates[nums[i]], 1);
        }

        return buffer;
    }
}

/// <summary>
/// Represents a generic Fenwick Tree that supports point updates and prefix queries.
/// The accumulation operation must be <b>associative</b> and <b>commutative</b>,
/// and the default value must be its <b>identity element</b>.
/// </summary>
internal sealed class FenwickTree<T>(int size, Func<T, T, T> accumulator, T defaultValue)
{
    private readonly T[] tree = [.. Enumerable.Repeat(defaultValue, size + 1)];

    private readonly Func<T, T, T> accumulator = accumulator;

    /// <summary>
    /// Gets the number of max indexes which can stored in fenwick tree.
    /// </summary>
    public int Size => size;

    /// <summary>
    /// Adds the specified value to the element at the given index
    /// and updates all Fenwick Tree nodes whose intervals contain it.
    /// Each node is responsible for an interval ending at its own index,
    /// with a length equal to <b>2^k</b>, where <b>k</b> is the 0-based position
    /// of the rightmost set bit in the node's index.
    /// </summary>
    /// <param name="index">The 1-based index to update.</param>
    /// <param name="value">The value to accumulate at the specified index.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the index is outside the range <b>[1, Size]</b>.
    /// </exception>
    public void Update(int index, T value)
    {
        if (index <= 0 || index > Size)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index),
                index,
                $"Index must be between 1 and {Size}.");
        }

        // Fenwick trees each node handles values from [nodeIndex - (nodeIndex & -nodeIndex) + 1, nodeIndex]
        // So we navigate from each node and update all the other nods whom interval are containing ours
        for (int nodeIndex = index; nodeIndex <= Size; nodeIndex += (nodeIndex & -nodeIndex))
        {
            tree[nodeIndex] = accumulator.Invoke(tree[nodeIndex], value);
        }
    }

    /// <summary>
    /// Calculates the accumulated value of all elements in the prefix [1, index].
    /// </summary>
    /// <param name="index">The 1-based ending index of the prefix. Zero returns the identity element.</param>
    /// <returns>The accumulated value of the specified prefix.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the index is outside the range [0, Size].
    /// </exception>
    public T Query(int index)
    {
        if (index < 0 || index > Size)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index),
                index,
                $"Index must be between 1 and {Size}.");
        }

        if (index == 0)
        {
            return defaultValue;
        }

        T result = defaultValue;

        // Fenwick trees each node handles values from [nodeIndex - (nodeIndex & -nodeIndex) + 1, nodeIndex]
        // So in order to get the parent of one node we flip the most right set bit of a node index
        for (int nodeIndex = index; nodeIndex != 0; nodeIndex -= (nodeIndex & -nodeIndex))
        {
            result = accumulator.Invoke(result, tree[nodeIndex]);
        }

        return result;
    }
}