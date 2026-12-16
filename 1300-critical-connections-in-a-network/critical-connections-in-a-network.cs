using System.Runtime.InteropServices;

public class Solution 
{
   public IList<IList<int>> CriticalConnections(int n, IList<IList<int>> connections)
    {
        // Build the graph by iterating though connection list
        Dictionary<int, List<int>> graph = [];
        foreach (IList<int> connection in connections)
        {
            int x = connection[0], y = connection[1];

            ref List<int>? xList = ref CollectionsMarshal.GetValueRefOrAddDefault(graph, x, out _);
            ref List<int>? yList = ref CollectionsMarshal.GetValueRefOrAddDefault(graph, y, out _);

            (xList ??= []).Add(y);
            (yList ??= []).Add(x);
        }

        // Build the metadata which will help us determine what edge is critcal or not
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
            // Edge is not critical since from both y and x we arrive to a upper node so edge (x, y) is not critical
            if (metadata.Up[x] == metadata.Up[y])
            {
                return true;
            }

            // Lazly resolve the actual value for x and y via changes
            int findX = Find(metadata.Up[x]), findY = Find(metadata.Up[y]);

            // Zero is not a valid value since we're starting nodecount from 1
            if (findX == 0 || findY == 0)
            {
                return false;
            }

            // Edge is not critical since from both y and x we arrive to a upper node so edge (x, y) is not critical
            return findX == findY;

            int Find(int x)
            {
                if (metadata.Changes[x] == 0)
                {
                    return x;
                }

                return metadata.Changes[x] = Find(metadata.Changes[x]);
            }
        }

        static GraphMetada DoDfsAndExtractGraphMetadata(int n, Dictionary<int, List<int>> graph)
        {
            int[] changes = new int[n + 1], up = new int[n];

            // Total number of nodes found in graph
            int nodeCnt = 0;

            // Array of storing which nodes have been already visited
            bool[] visited = new bool[n];

            // Iterate through nodes and do a dfs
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
                // Assume intially we cant go anywhere up
                up[x] = ++nodeCnt;

                // Mark as visited
                visited[x] = true;

                foreach (int y in graph[x])
                {
                    // Ignore parent since (x, y) is same as (y, x) in unorientated graph
                    if (y == parent)
                    {
                        continue;
                    }

                    // Ignore aleady visited nodes
                    if (!visited[y])
                    {
                        Dfs(y, x);
                    }

                    // Update the earliest node we have access from x that we can visit via a back move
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