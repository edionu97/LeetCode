
using System.Runtime.InteropServices;

public class Solution
{
    /// <summary>
    /// Computes the skyline formed by a collection of buildings using a Sweep Line algorithm.
    /// Processes buildings in ascending order of their X coordinates, maintaining a max heap
    /// to efficiently determine the tallest active building. Expired buildings are removed
    /// lazily when they reach the top of the heap.
    ///
    /// Time Complexity: O(n log n), where n is the number of buildings.
    /// Space Complexity: O(n), for the coordinate set, event dictionaries, heap and auxiliary arrays.
    /// </summary>
    public IList<IList<int>> GetSkyline(int[][] buildings)
    {
        // Store building indexes by their starting and ending coordinates.
        Dictionary<int, List<int>> appear = [];
        Dictionary<int, List<int>> disappear = [];

        // SortedSet keeps all unique X coordinates in ascending order.
        SortedSet<int> xses = [];

        for (int i = 0; i < buildings.Length; ++i)
        {
            int left = buildings[i][0];
            int right = buildings[i][1];

            xses.Add(left);
            xses.Add(right);

            ref List<int>? appearList = ref CollectionsMarshal.GetValueRefOrAddDefault(appear, left, out _);

            ref List<int>? disappearList = ref CollectionsMarshal.GetValueRefOrAddDefault(disappear, right, out _);

            (appearList ??= []).Add(i);
            (disappearList ??= []).Add(i);
        }

        // Max heap storing building indexes, prioritized by height.
        // Negative heights turn the min-heap into a max-heap.
        PriorityQueue<int, int> maxHeap = new(buildings.Length);

        // Tracks buildings that have ended.
        // A building is removed from the heap lazily when it reaches the top.
        bool[] disappearedBuildings = new bool[buildings.Length];

        int currentMax = 0;
        IList<IList<int>> result = [];

        // Sweep the X axis from left to right.
        foreach (int currentX in xses)
        {
            // Mark buildings ending at the current coordinate as inactive.
            // Buildings are represented by half-open intervals [left, right).
            if (disappear.TryGetValue(currentX, out List<int>? disappearing))
            {
                foreach (int buildingIdx in disappearing)
                {
                    disappearedBuildings[buildingIdx] = true;
                }
            }

            // Add buildings starting at the current coordinate.
            if (appear.TryGetValue(currentX, out List<int>? appearing))
            {
                foreach (int buildingIdx in appearing)
                {
                    maxHeap.Enqueue(buildingIdx, -buildings[buildingIdx][2]);
                }
            }

            // Lazy deletion: remove expired buildings only when they reach the heap top.
            while (maxHeap.Count > 0 && disappearedBuildings[maxHeap.Peek()])
            {
                maxHeap.Dequeue();
            }

            // The heap top represents the tallest currently active building.
            int height = 0;
            maxHeap.TryPeek(out _, out height);
            height = -height;

            // Add a skyline point only when the maximum height changes.
            if (height == currentMax)
            {
                continue;
            }

            currentMax = height;
            result.Add([currentX, height]);
        }

        return result;
    }
}
