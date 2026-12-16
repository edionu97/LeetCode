using System.Runtime.InteropServices;

public class Solution 
{
    public int NumDistinct(string s, string t)
    {
        // Build a directed transition graph based on consecutive characters in t.
        // Each transition stores the remaining subsequence length for that occurrence.
        Dictionary<char, Dictionary<char, List<int>>> transitionGraph = [];

        for (int i = t.Length - 1; i >= 0; --i)
        {
            // Get or create the transitions available from the current character.
            ref Dictionary<char, List<int>>? transitions =
                ref CollectionsMarshal.GetValueRefOrAddDefault(transitionGraph, t[i], out _);

            transitions ??= [];

            // If there is a following character, register the transition to it.
            if (t.Length - i - 1 > 0)
            {
                ref List<int>? afterICount =
                    ref CollectionsMarshal.GetValueRefOrAddDefault(transitions, t[i + 1], out _);

                // Store the length of the suffix starting at the next position.
                (afterICount ??= []).Add(t.Length - i - 1);

                continue;
            }

            // Mark transition to end of string
            transitions['#'] = [0];
        }

        // Pad s with a extra hashtag to make code easier
        s += '#';

        long[,] dp = new long[s.Length, t.Length + 1];

        for (int i = s.Length - 2; i >= 0; --i)
        {
            if (!transitionGraph.TryGetValue(s[i], out Dictionary<char, List<int>>? allowedChars))
            {
                continue;
            }

            for (int j = i + 1; j < s.Length; ++j)
            {
                // Check if edge (s[i], s[j]) exists in graph, and skip if does not exist
                // Meaning beeing in s[i] we can go ony to characters from allowedChars
                if (!allowedChars.TryGetValue(s[j], out List<int>? values))
                {
                    continue;
                }

                if (s[j] == '#')
                {
                    dp[i, 1]++;
                    continue;
                }

                foreach (var l in values)
                {
                    if (dp[j, l] == 0)
                    {
                        continue;
                    }

                    dp[i, l + 1] += dp[j, l];
                }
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