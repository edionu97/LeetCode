
using System.Runtime.InteropServices;

public class Solution
{
    public int NumDistinct(string s, string t)
    {
        if (t.Length == 0)
            return 1;

        if (s.Length < t.Length)
            return 0;

        // Build a directed transition graph based on consecutive characters in t.
        // Each transition stores the remaining subsequence length for that occurrence.
        Dictionary<char, Dictionary<char, List<int>>> transitionGraph = [];

        for (int i = t.Length - 1; i >= 0; --i)
        {
            ref Dictionary<char, List<int>>? transitions =
                ref CollectionsMarshal.GetValueRefOrAddDefault(
                    transitionGraph, t[i], out _);

            transitions ??= [];

            if (i < t.Length - 1)
            {
                ref List<int>? afterICount =
                    ref CollectionsMarshal.GetValueRefOrAddDefault(
                        transitions, t[i + 1], out _);

                (afterICount ??= []).Add(t.Length - i - 1);
                continue;
            }

            // Mark transition to end of string.
            transitions['#'] = [0];
        }

        // Pad s with an extra hashtag.
        s += '#';

        long[,] dp = new long[s.Length, t.Length + 1];

        // sums[c, l] stores the sum of dp[j, l] for processed positions
        // j to the right of the current position, where s[j] == c.
        long[,] sums = new long[128, t.Length + 1];

        for (int i = s.Length - 2; i >= 0; --i)
        {
            if (transitionGraph.TryGetValue(s[i], out Dictionary<char, List<int>>? allowedChars))
            {
                foreach (var (nextChar, values) in allowedChars)
                {
                    if (nextChar == '#')
                    {
                        dp[i, 1]++;
                        continue;
                    }

                    foreach (int l in values)
                    {
                        dp[i, l + 1] += sums[nextChar, l];
                    }
                }
            }

            // Update cumulative sums only after computing the current row.
            int currentChar = s[i];

            for (int l = 1; l <= t.Length; ++l)
            {
                sums[currentChar, l] += dp[i, l];
            }
        }

        long res = 0;

        for (int i = 0; i < s.Length - 1; ++i)
        {
            res += dp[i, t.Length];
        }

        return (int)res;
    }
}
