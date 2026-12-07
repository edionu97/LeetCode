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

        FenwickTree fenwickTree = new(compressedCoordinates.Count);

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
/// Represents a Fenwick Tree that supports point updates and prefix sum queries.
/// </summary>
internal sealed class FenwickTree(int size)
{
    private readonly int[] tree = new int[size + 1];

    /// <summary>
    /// Gets the number of elements that can be stored in the Fenwick Tree.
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
    /// <param name="value">The value to add at the specified index.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the index is outside the range <b>[1, Size]</b>.
    /// </exception>
    public void Update(int index, int value)
    {
        if (index <= 0 || index > Size)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index),
                index,
                $"Index must be between 1 and {Size}.");
        }

        for (int nodeIndex = index; nodeIndex <= Size; nodeIndex += nodeIndex & -nodeIndex)
        {
            tree[nodeIndex] += value;
        }
    }

    /// <summary>
    /// Calculates the prefix sum of all elements in the range [1, index].
    /// </summary>
    /// <param name="index">The 1-based ending index of the prefix. Zero returns 0.</param>
    /// <returns>The sum of the specified prefix.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the index is outside the range <b>[0, Size]</b>.
    /// </exception>
    public int Query(int index)
    {
        if (index < 0 || index > Size)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index),
                index,
                $"Index must be between 0 and {Size}.");
        }

        int result = 0;

        for (int nodeIndex = index; nodeIndex != 0; nodeIndex -= nodeIndex & -nodeIndex)
        {
            result += tree[nodeIndex];
        }

        return result;
    }
}
