public class Solution 
{
    public int[] SumOfDistancesInTree(int n, int[][] edges)
    {
        // Compute the degree of each node
        int[] degree = new int[n];

        foreach (int[] edge in edges)
        {
            ++degree[edge[0]];
            ++degree[edge[1]];
        }

        // Build the graph and represent it via adjacency list
        List<int>[] graph = new List<int>[n];

        for (int i = 0; i < n; ++i)
        {
            graph[i] = new List<int>(degree[i]);
        }

        foreach (int[] edge in edges)
        {
            graph[edge[0]].Add(edge[1]);
            graph[edge[1]].Add(edge[0]);
        }

        int[] result = new int[n];

        // Do a dfs and get tree metadata
        var (parent, down, dfs) = DoDfsOnTree(start: 0);

        // Re-root the tree and compute the distance sums
        for (int i = 1; i < n; ++i)
        {
            int node = dfs[i];

            // When re-rooting the tree at the current node, its descendants become closer by 1.
            // The remaining nodes become farther by 1, except for the parent whose distance change
            // is offset by the current node's distance change.
            result[node] = result[parent[node]] + n - 2 * (down[node] + 1);
        }

        return result;

        DfsMetadata DoDfsOnTree(int start)
        {
            // Declare the outcome arrays
            int[] traversal = new int[n];
            int[] down = new int[n];
            int[] parent = new int[n];

            // Do a dfs and store required information
            int idx = 0;
            Dfs(start, -1, 0);

            return new DfsMetadata(parent, down, traversal);

            /*
            * Does a depth first search in order to get information about each node
            */
            void Dfs(int node, int p, int depth)
            {
                // Add node in traversal
                traversal[idx++] = node;

                // Track parent of current node
                parent[node] = p;

                // Accumulate the distance from the starting node to all other nodes
                result[start] += depth;

                foreach (int child in graph[node])
                {
                    if (child == p)
                    {
                        continue;
                    }

                    Dfs(child, node, depth + 1);

                    // All descendants of a child are also descendants of current node
                    // Include also the child in computation
                    down[node] += 1 + down[child];
                }
            }
        }
    }

    private readonly record struct DfsMetadata(int[] Parent, int[] Down, int[] Traversal);
}