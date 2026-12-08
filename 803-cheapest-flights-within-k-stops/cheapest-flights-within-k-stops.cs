public class Solution 
{
    /// Finds the minimum cost to travel from the source to the destination
    /// using at most k intermediate stops.
    /// </summary>
    /// <param name="n">The number of cities.</param>
    /// <param name="flights">The available directed flights, represented as [from, to, cost].</param>
    /// <param name="src">The source city.</param>
    /// <param name="dst">The destination city.</param>
    /// <param name="k">The maximum number of intermediate stops allowed.</param>
    /// <returns>The minimum travel cost, or -1 if no valid route exists.</returns>
    public int FindCheapestPrice(int n, int[][] flights, int src, int dst, int k)
    {
        // Build adjency list
        List<Edge>[] graph = BuildAdjacencyList(n, flights);

        // dp[i][j] represents the minimum cost to reach node i using exactly j flights.
        long[][] dp = InitializeDpMatrix(n, k);

        // Initialize the source with a cost of 0 since no flights have been taken yet.
        dp[src][0] = 0;

        // Process states in BFS order, level by level, where each level represents the number of flights taken.
        Queue<State> queue = new([new State(src, 0)]);

        // Track processed states to avoid expanding the same (node, flights used) state multiple times.
        bool[,] visited = new bool[n, k + 2];
        while (queue.Count > 0)
        {
            var (from, stops) = queue.Dequeue();

            // Skip states that have already been processed.
            if (visited[from, stops])
            {
                continue;
            }
            visited[from, stops] = true;

            // Skip nodes with no outgoing flights.
            if (graph[from] is null)
            {
                continue;
            }

            foreach (var (to, cost) in graph[from])
            {
                // A route with at most k intermediate stops can contain at most k + 1 flights.
                if (stops + 1 > k + 1)
                {
                    continue;
                }

                // Relax the transition by updating the minimum cost to reach the destination using exactly one more flight.
                if(dp[from][stops] + cost >= dp[to][stops + 1])
                {
                    continue;
                }

                if(visited[to, stops + 1])
                {
                    continue;
                }

                dp[to][stops + 1] = dp[from][stops] + cost;
                queue.Enqueue(new State(to, stops + 1));
            }
        }

        // The destination may be reached using any number of flights from 0 to k + 1, so compute the minimum value
        long minCost = int.MaxValue;
        for (int i = 0; i < k + 2; ++i)
        {
            minCost = Math.Min(minCost, dp[dst][i]);
        }

        return minCost == int.MaxValue ? -1 : (int)minCost;

        /// <summary>
        /// Builds an adjacency list representing the directed flight graph.
        /// Each node stores its outgoing flights and their associated costs.
        /// </summary>
        static List<Edge>[] BuildAdjacencyList(int n, int[][] flights)
        {
            List<Edge>[] graph = new List<Edge>[n];

            foreach (int[] flight in flights)
            {
                int from = flight[0];
                int to = flight[1];
                int cost = flight[2];

                (graph[from] ??= []).Add(new Edge(to, cost));
            }

            return graph;
        }

        /// <summary>
        /// Initializes the DP matrix with infinity values.
        /// Each row represents a node, and each column represents the exact number of flights taken.
        /// </summary>
        static long[][] InitializeDpMatrix(int n, int k)
        {
            long[][] dp = new long[n][];

            for (int i = 0; i < n; ++i)
            {
                dp[i] = new long[k + 2];
                Array.Fill(dp[i], int.MaxValue);
            }

            return dp;
        }
    }

    /// <summary>
    /// Represents a state in the layered graph, identified by the current node
    /// and the number of flights taken to reach it.
    /// </summary>
    private readonly record struct State(int Node, int Stops);

    /// <summary>
    /// Represents a directed flight to another node and its associated cost.
    /// </summary>
    private readonly record struct Edge(int To, int Cost);
}