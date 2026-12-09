public class Solution 
{
    private readonly static int MOD = 1000000007;

    public int CreateSortedArray(int[] instructions)
    {
        // Bulild a fenwick tree on the whole domain
        FenwickTree fenwickTree = new(100000);

        int cost = 0;
        for (int i = 0; i < instructions.Length; ++i)
        {
            // Count numbers which are less than curent number
            int less = fenwickTree.Query(instructions[i] - 1);

            // equal = fenwickTree.Query(instructions[i]) - fenwickTree.Query(instructions[i] - 1)
            // less = fenwickTree.Query(instructions[i] - 1)
            // greater = total - equal - less = total - fenwickTree.Query(instructions[i]) + fenwickTree.Query(instructions[i] - 1) - fenwickTree.Query(instructions[i] - 1) = total - fenwickTree.Query(instructions[i])
            int greater = i - fenwickTree.Query(instructions[i]);

            // Count frequency of the current num
            fenwickTree.Update(instructions[i], 1);

            // Compute the cost
            cost = (cost + Math.Min(less, greater)) % MOD;
        }

        return cost % MOD;
    }

    /// <summary>
    /// Represents a generic Fenwick Tree that supports point updates and prefix queries.
    /// The accumulation operation must be <b>associative</b> and <b>commutative</b>,
    /// and the default value must be its <b>identity element</b>.
    /// </summary>
    public sealed class FenwickTree(int size)
    {
        private readonly int[] tree = new int[size + 1];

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
        public void Update(int index, int value)
        {
            // Fenwick trees each node handles values from [nodeIndex - (nodeIndex & -nodeIndex) + 1, nodeIndex]
            // So we navigate from each node and update all the other nods whom interval are containing ours
            for (int nodeIndex = index; nodeIndex <= Size; nodeIndex += (nodeIndex & -nodeIndex))
            {
                tree[nodeIndex] += value;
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
        public int Query(int index)
        {
            if (index == 0)
            {
                return 0;
            }

            int result = 0;

            // Fenwick trees each node handles values from [nodeIndex - (nodeIndex & -nodeIndex) + 1, nodeIndex]
            // So in order to get the parent of one node we flip the most right set bit of a node index
            for (int nodeIndex = index; nodeIndex != 0; nodeIndex -= (nodeIndex & -nodeIndex))
            {
                result += tree[nodeIndex];
            }

            return result;
        }
    }
}