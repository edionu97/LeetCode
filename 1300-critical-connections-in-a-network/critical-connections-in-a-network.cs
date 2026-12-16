using System.Runtime.InteropServices;

public class Solution 
{
    /// <summary>
    /// Finds all critical connections (bridges) in an undirected network.
    /// Uses DFS to assign traversal indices and a Union-Find-like structure
    /// to track and merge reachable DFS representatives.
    /// An edge is critical if its endpoints resolve to different representatives.
    /// </summary>
    /// <param name="n">The number of nodes in the network.</param>
    /// <param name="connections">The undirected edges connecting the nodes.</param>
    /// <returns>A collection containing all critical connections.</returns>
    public IList<IList<int>> CriticalConnections(int n, IList<IList<int>> connections)
    {
        // Build the graph by iterating through the connection list.
        Dictionary<int, List<int>> graph = [];
        foreach (IList<int> connection in connections)
        {
            int x = connection[0], y = connection[1];

            ref List<int>? xList = ref CollectionsMarshal.GetValueRefOrAddDefault(graph, x, out _);
            ref List<int>? yList = ref CollectionsMarshal.GetValueRefOrAddDefault(graph, y, out _);

            (xList ??= []).Add(y);
            (yList ??= []).Add(x);
        }

        // Extract the DFS metadata used to determine which connections are critical.
        GraphMetada graphMetadata = DoDfsAndExtractGraphMetadata(n, graph);

        List<IList<int>> criticalEdges = [];
        foreach (IList<int> connection in connections)
        {
            if (IsNotCritical(connection[0], connection[1], graphMetadata))
            {
                continue;
            }

            criticalEdges.Add(connection);
        }

        return criticalEdges;

        bool IsNotCritical(int x, int y, GraphMetada metadata)
        {
            // If both endpoints have the same representative,
            // they are connected through the DFS traversal.
            if (metadata.Up[x] == metadata.Up[y])
            {
                return true;
            }

            // Resolve the final representatives by following the Changes links.
            int findX = Find(metadata.Up[x]), findY = Find(metadata.Up[y]);

            // Zero is not a valid representative since node counting starts from 1.
            if (findX == 0 || findY == 0)
            {
                return false;
            }

            // The edge is not critical if both endpoints resolve to the same representative.
            return findX == findY;

            int Find(int x)
            {
                // A zero value in Changes means that the current index is a representative.
                if (metadata.Changes[x] == 0)
                {
                    return x;
                }

                // Compress the path by linking the current index directly to its final representative.
                return metadata.Changes[x] = Find(metadata.Changes[x]);
            }
        }

        static GraphMetada DoDfsAndExtractGraphMetadata(int n, Dictionary<int, List<int>> graph)
        {
            int[] changes = new int[n + 1], up = new int[n];

            // Total number of nodes discovered during DFS.
            int nodeCnt = 0;

            // Tracks which nodes have already been visited.
            bool[] visited = new bool[n];

            // Start DFS from every unvisited node.
            for (int i = 0; i < n; ++i)
            {
                if (visited[i])
                {
                    continue;
                }

                Dfs(i, null);
            }

            return new GraphMetada
            {
                Changes = changes,
                Up = up
            };

            void Dfs(int x, int? parent)
            {
                // Assign a unique DFS index to the current node.
                up[x] = ++nodeCnt;

                // Mark the current node as visited.
                visited[x] = true;

                foreach (int y in graph[x])
                {
                    // Ignore the parent edge because the graph is undirected.
                    if (y == parent)
                    {
                        continue;
                    }

                    // Explore unvisited neighbors recursively.
                    if (!visited[y])
                    {
                        Dfs(y, x);
                    }

                    // If the neighbor has a smaller DFS representative,
                    // redirect the current representative to that index.
                    // This records the ability to reach an earlier DFS position.
                    if (up[x] > up[y])
                    {
                        changes[up[x]] = up[y];
                        up[x] = up[y];
                    }
                }
            }
        }
    }

    private readonly struct GraphMetada
    {
        public readonly int[] Up { get; init; }

        public readonly int[] Changes { get; init; }
    }
}