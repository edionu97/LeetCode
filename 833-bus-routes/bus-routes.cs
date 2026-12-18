using System.Runtime.InteropServices;

public class Solution 
{
    public int NumBusesToDestination(int[][] routes, int source, int target)
    {
        if(source == target)
        {
            return 0;
        }

        Dictionary<int, HashSet<int>> stationToRouteMap = [];

        // For each station build a map to get all the accessible routes from that station
        for (int sIdx = 0; sIdx < routes.Length; ++sIdx)
        {
            foreach (int station in routes[sIdx])
            {
                ref HashSet<int>? toRoutes = ref CollectionsMarshal
                    .GetValueRefOrAddDefault(stationToRouteMap, station, out _);

                (toRoutes ??= []).Add(sIdx);
            }
        }

        if (!stationToRouteMap.ContainsKey(source) || !stationToRouteMap.ContainsKey(target))
        {
            return -1;
        }

        Dictionary<int, HashSet<int>> graph = [];

        // Now build the graph, by replacing all the stations with the accessible routes that we can go from that station
        // Do not keep duplicated => use a set to mark the distinct routes
        for (int sIdx = 0; sIdx < routes.Length; ++sIdx)
        {
            graph[sIdx] = [];

            foreach (int station in routes[sIdx])
            {
                graph[sIdx].UnionWith(stationToRouteMap[station]);
            }

            graph[sIdx].Remove(sIdx);
        }

        return StartMultiSourceBfs(stationToRouteMap, graph, source, target);

        static int StartMultiSourceBfs(Dictionary<int, HashSet<int>> stationMap, Dictionary<int, HashSet<int>> graph, int start, int end)
        {
            // Create a queue for doing the bfs
            Queue<Pair> queue = [];

            // Array for storing which node has already been visited
            bool[] visisted = new bool[graph.Count];

            // Any of the routes accesible from the start point will be a start for our bfs
            foreach (int startRoute in stationMap[start])
            {
                // Add in queue the start point
                queue.Enqueue(new Pair(startRoute, 1));

                // Mark it as already visited
                visisted[startRoute] = true;
            }

            while (queue.Count > 0)
            {
                Pair element = queue.Dequeue();

                // We've a route that can be used to arrive to end node
                if (stationMap[end].Contains(element.Node))
                {
                    return element.Cost;
                }

                foreach (int route in graph[element.Node])
                {
                    if (visisted[route])
                    {
                        continue;
                    }

                    visisted[route] = true;

                    queue.Enqueue(new Pair(route, element.Cost + 1));
                }
            }

            return -1;
        }
    }

    private readonly record struct Pair(int Node, int Cost);
}