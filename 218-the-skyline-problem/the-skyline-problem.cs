using System.Runtime.InteropServices;

public class Solution 
{
    public IList<IList<int>> GetSkyline(int[][] buildings)
    {
        // For each building create two arrays storing when that building appears (at what coordinate) and when is that building not relevant
        Dictionary<int, List<int>> appear = [], disappear = [];

        for (int i = 0; i < buildings.Length; ++i)
        {
            int left = buildings[i][0];
            int right = buildings[i][1];

            ref List<int>? appearList = ref CollectionsMarshal.GetValueRefOrAddDefault(appear, left, out _);
            ref List<int>? dissapearList = ref CollectionsMarshal.GetValueRefOrAddDefault(disappear, right, out _);

            (appearList ??= []).Add(i);
            (dissapearList ??= []).Add(i);
        }

        // Get the keys in ordered set
        int[] xses = [.. appear.Keys.Concat(disappear.Keys).Distinct().Order()];

        // Create a max heap to store the tallest visible building
        PriorityQueue<int, int> maxHeap = new();

        // Track the buildings which are dissapeared/not visible
        HashSet<int> disappearedBuildings = [];

        // Iterate all the intervals in the ox axe
        int? currentMax = null;

        IList<IList<int>> result = [];
        foreach (int currentX in xses)
        {
            // When we are in one interval, mark all the buildings that will expire to that interval
            ref List<int>? dissapearing = ref CollectionsMarshal.GetValueRefOrAddDefault(disappear, currentX, out _);
            foreach (int buildingIdx in dissapearing ?? [])
            {
                disappearedBuildings.Add(buildingIdx);
            }

            // Add in max heap all the items that become visible at curent currentX
            ref List<int>? appearing = ref CollectionsMarshal.GetValueRefOrAddDefault(appear, currentX, out _);
            foreach (int buildingIdx in appearing ?? [])
            {
                maxHeap.Enqueue(buildingIdx, -buildings[buildingIdx][2]);
            }

            // Perform lazy deletion of the items that are no longer visibile on the sweep line
            while (maxHeap.Count > 0 && disappearedBuildings.Contains(maxHeap.Peek()))
            {
                maxHeap.Dequeue();
            }

            // Compute the maximum height of the builiding up untill now
            int height = 0;
            maxHeap.TryPeek(out _, out height);
            height = -height;

            if(height == currentMax)
            {
                continue;
            }

            result.Add([currentX, (int)(currentMax = height)]);
        }

        return result;
    }
}