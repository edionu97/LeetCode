public class Solution 
{
    public int[] SumOfDistancesInTree(int n, int[][] edges)
    {
        // Build the graph and represent it via adjacency list
        List<int>[] graph = new List<int>[n];
        foreach (int[] edge in edges)
        {
            (graph[edge[0]] ??= []).Add(edge[1]);
            (graph[edge[1]] ??= []).Add(edge[0]);
        }

        // Do a dfs and get tree metadata
        var (parent, down, level, dfs) = DoDfsOnTree(start: 0);

        int[] result = new int[n];

        // Intially compute the distance from start node(0) to all the other nodes in graph 
        // Level[i] gives us the distance between start node and node i
        for(int i = 0; i < n; ++i)
        {
            result[0] += level[i];
        }

        for(int i = 1; i < n; ++i)
        {
            int node = dfs[i];

            // When re-rooting the tree at the current node, its descendants become closer by 1.
            // The remaining nodes become farther by 1, except for the parent whose distance remain the same.
            result[node] = result[parent[node]] - down[node] + (n - 1 - down[node]) - 1;
        }

        return result;

        DfsMetadata DoDfsOnTree(int start)
        {
            // Declare the outcome arrays
            int[] traversal = new int[n];
            int[] down = new int[n];
            int[] parent = new int[n];
            int[] level = new int[n];
            bool[] visited = new bool[n];

            // Do a dfs and store required information
            int idx = 0;
            Dfs(start, -1);

            return new DfsMetadata(parent, down, level, traversal);

            /*
            * Does a depth first search in order to get information about each node
            */
            void Dfs(int node, int p)
            {
                // Add node in traversal
                traversal[idx++] = node;

                // Track parent of current node
                parent[node] = p;

                // Mark node as visited
                visited[node] = true;

                // If there is a parent, update its related information
                if (p != -1)
                {
                    level[node] = level[p] + 1;
                }

                foreach (int child in graph[node] ?? [])
                {
                    if (visited[child])
                    {
                        continue;
                    }

                    Dfs(child, node);

                    // All descendants of a child are also descendats of curret node
                    // Include also the child in computation
                    down[node] += 1 + down[child];
                }
            }
        }
    }

    private readonly record struct DfsMetadata(int[] Parent, int[] Down, int[] Level, int[] Traversal);
}