using System.Numerics;
using System.Runtime.InteropServices;

public class Solution 
{
    public string ShortestSuperstring(string[] words)
    {
        // Compute the overlap of all the words in the array
        int[,] overlaps = ComputeOverlap(words);

        // In order to improve perfomance, we ca geberate all the sets which can be created with n nodes
        // Each bit i from mask binary representation indicate data is 1 if node i belongs to set or false otherwise
        List<uint>[] maskMap = GroupBitMasksByCardinality(words.Length);

        // dp[i, mask] stores the minimum superstring length that ends with word i and contains all words whose corresponding bits are set in mask.
        SuperstringDpState[,] dp = new SuperstringDpState[words.Length, 1u << words.Length];

        // Intitialze the matrix with default values
        MemoryMarshal.CreateSpan(ref dp[0, 0], dp.Length).Fill(new SuperstringDpState());

        // Intially we have only one word in dp so the min superstring size = word[i].Length
        for (int i = 0; i < words.Length; ++i)
        {
            uint mask = 1u << i;
            dp[i, mask] = new SuperstringDpState(Node: i, Cost: words[i].Length, Parent: -1, ParentMask: mask);
        }

        // In order we process all the combinations between 2, 3, 4, .., n nodes
        for (int k = 2; k <= words.Length; ++k)
        {
            for (int i = 0; i < words.Length; ++i)
            {
                foreach (uint mask in maskMap[k])
                {
                    // From all the masks containing exactly k set bits of one ignore those which does not have the i bit set
                    if ((mask & (1u << i)) == 0)
                    {
                        continue;
                    }

                    // Having the current mask containing the node i find also those masks which are containing the node j
                    for (int j = 0; j < words.Length; ++j)
                    {
                        // Skip same node since will not produce a mask of desired cardinality
                        // Or skip the masks which are not containing node j
                        if (j == i || (mask & (1u << j)) == 0)
                        {
                            continue;
                        }

                        // Compute the mask without node i (we're now adding node i, so it should not exist in combindation of node j)
                        // In order to do that we reverse compute the 2^i, we negate it and than we do a bitwise and to get the value of mask without bit i
                        uint maskWithoutI = mask & ~(1u << i);

                        // We take the node j and we put it in front of node i 
                        // The cost we obtain here is len(words[j] + words[i] - overlap[j, i])
                        // And we always store the minimum value since we want to minimise the global length of the superstring
                        int newCost = dp[j, maskWithoutI].Cost + words[i].Length - overlaps[j, i];

                        if (dp[i, mask].Cost > newCost)
                        {
                            dp[i, mask] = new SuperstringDpState(Node: i, Cost: newCost, Parent: j, ParentMask: maskWithoutI);
                        }
                    }
                }
            }
        }

        return ReconstructSuperstring(dp, words);

        /*
        * Groups all non-empty bitmasks by their cardinality (number of set bits).
        * Each bitmask is stored in the list corresponding to its population count.
        */
        static List<uint>[] GroupBitMasksByCardinality(int size)
        {
            List<uint>[] lists = new List<uint>[size + 1];

            uint maxValue = ((uint)1 << size) - 1;
            for (uint mask = 1; mask <= maxValue; ++mask)
            {
                (lists[BitOperations.PopCount(mask)] ??= []).Add(mask);
            }

            return lists;
        }

        /*
        * Reconstructs the shortest superstring using the DP states and their parent information.
        */
        static string ReconstructSuperstring(SuperstringDpState[,] dp, string[] words)
        {
            // Find the minimum-cost state containing all words, regardless of the ending word.
            SuperstringDpState minCostMetadata = new();

            // For n words, the mask containing all nodes is (1 << n) - 1.
            for (int i = 0, mask = (1 << words.Length) - 1; i < words.Length; ++i)
            {
                // Skip states that cannot improve the current minimum.
                if (minCostMetadata.Cost <= dp[i, mask].Cost)
                {
                    continue;
                }

                minCostMetadata = dp[i, mask];
            }

            // Allocate a buffer with exactly the length of the shortest superstring.
            Span<char> superStringBuffer = stackalloc char[minCostMetadata.Cost];

            superStringBuffer.Clear();

            while (true)
            {
                var (wordIdx, cost, wordParentIdx, mask) = minCostMetadata;

                // Place the current word at its corresponding position in the superstring.
                // Overlapping characters are overwritten, preserving the shared prefix/suffix.
                words[wordIdx].CopyTo(superStringBuffer[(cost - words[wordIdx].Length)..]);

                // Stop when the initial DP state is reached.
                if (wordParentIdx == -1)
                {
                    break;
                }

                // Follow the parent state to reconstruct the previous word.
                minCostMetadata = dp[wordParentIdx, mask];
            }

            return superStringBuffer.ToString();
        }
    }

    /// <summary>
    /// Computes the pairwise suffix-prefix overlap lengths for all words.
    /// For each pair of distinct words, calculates the overlap in both directions
    /// and stores the results in a matrix where overlap[i, j] represents the
    /// longest suffix of words[i] that matches a prefix of words[j].
    /// </summary>
    /// <param name="words">The input words for which pairwise overlaps are computed.</param>
    /// <returns>A matrix where overlap[i, j] contains the length of the longest suffix of words[i] matching a prefix of words[j].</returns>
    private static int[,] ComputeOverlap(string[] words)
    {
        Span<char> buffer = stackalloc char[40];
        Span<int> kmpPrefix = stackalloc int[40];

        int[,] overlap = new int[words.Length, words.Length];
        for (int i = 0; i < words.Length; ++i)
        {
            for (int j = i + 1; j < words.Length; ++j)
            {
                overlap[i, j] = ComputeLongestSuffixPrefixOverlap(words[i], words[j], buffer, kmpPrefix);
                overlap[j, i] = ComputeLongestSuffixPrefixOverlap(words[j], words[i], buffer, kmpPrefix);
            }
        }

        return overlap;

        /*
        * Computes the length of the longest suffix of a that matches a prefix of b,
        * using a modified version of the KMP prefix function that limits the maximum possible overlap.
        */
        static int ComputeLongestSuffixPrefixOverlap(ReadOnlySpan<char> a, ReadOnlySpan<char> b, Span<char> buffer, Span<int> kmpPrefix)
        {
            // Concatenate b and a so that matching prefixes of b against suffixes of a can be computed using the KMP prefix function.
            b.CopyTo(buffer);
            a.CopyTo(buffer[b.Length..]);

            // Initialize the prefix function.
            kmpPrefix[0] = 0;

            int maxAllowedPrefixSize = Math.Min(b.Length, a.Length);

            for (int i = 1, k = 0; i < a.Length + b.Length; ++i)
            {
                // Fall back to the previous longest border on mismatch.
                // Also enforce the maximum possible overlap, which cannot exceed the length of either input string.
                while ((k > 0 && buffer[i] != buffer[k]) || (k >= maxAllowedPrefixSize))
                {
                    k = kmpPrefix[k - 1];
                }

                // Extend the current prefix match when the characters are equal.
                if (buffer[i] == buffer[k])
                {
                    ++k;
                }

                // Store the longest valid prefix match ending at the current position.
                kmpPrefix[i] = k;
            }

            // The final prefix function value represents the longest suffix of a that matches a prefix of b.
            return kmpPrefix[a.Length + b.Length - 1];
        }
    }


    /// <summary>
    /// Represents a dynamic programming state, storing the minimum superstring cost
    /// and the parent information required to reconstruct the solution.
    /// </summary>
    private readonly record struct SuperstringDpState(int Node, int Cost, int Parent, uint ParentMask)
    {
        /// <summary>
        /// Initializes an unreachable DP state with an infinite cost
        /// and no parent information.
        /// </summary>
        public SuperstringDpState() : this(-1, int.MaxValue, -1, 0)
        {
        }
    }
}