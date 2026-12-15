public class Solution 
{
    private readonly static int[] Dx = [-1, 1, 0, 0];
    private readonly static int[] Dy = [0, 0, -1, 1];

    public int TrapRainWater(int[][] heightMap)
    {
        int rowNum = heightMap.Length, colNum = heightMap[0].Length;

        // Initialize a min-heap with all boundary cells.
        // Each priority represents the minimum effective water level
        // required to reach that cell from the outside.
        PriorityQueue<Point, int> maxAllowedWatter = GetWaterEscapingPoints(heightMap, rowNum, colNum);

        bool[,] visited = new bool[rowNum, colNum];

        int totalWatter = 0;

        // Process cells in ascending order of their effective water level.
        // The lowest reachable boundary level determines how high water
        // can accumulate before escaping from the region.
        while (maxAllowedWatter.Count > 0)
        {
            maxAllowedWatter.TryDequeue(out Point point, out int maxAllowedWatterLevel);

            // The cell has now been finalized: because we use a min-heap
            // and minimax transitions, its first discovered effective level
            // is optimal.
            visited[point.X, point.Y] = true;

            for (int i = 0; i < Dx.Length; ++i)
            {
                int newX = point.X + Dx[i];
                int newY = point.Y + Dy[i];

                // Skip out-of-bounds cells and cells already discovered.
                if (!(newX >= 0 && newY >= 0 && newX < rowNum && newY < colNum && !visited[newX, newY]))
                {
                    continue;
                }

                // Mark at enqueue time to prevent inserting the same cell
                // multiple times. Its first discovery is optimal because
                // cells are processed in non-decreasing minimax level.
                visited[newX, newY] = true;

                // The effective water level cannot be lower than the current
                // boundary level or the neighbor's own terrain height.
                int newMaxAllowedWatterLevel = Math.Max(maxAllowedWatterLevel, heightMap[newX][newY]);

                // If the effective level exceeds the terrain height,
                // the difference is the amount of water trapped here.
                totalWatter += newMaxAllowedWatterLevel - heightMap[newX][newY];

                // Continue propagating the effective water level inward.
                maxAllowedWatter.Enqueue(new Point(newX, newY), newMaxAllowedWatterLevel);
            }
        }

        return totalWatter;

        static PriorityQueue<Point, int> GetWaterEscapingPoints(int[][] heightMap, int rowNum, int colNum)
        {
            bool[,] used = new bool[rowNum, colNum];

            PriorityQueue<Point, int> maxAllowedWatter = new();

            // Add the top and bottom boundaries.
            // 'used' prevents corner cells from being inserted twice.
            for (int j = 0; j < colNum; ++j)
            {
                if (!used[0, j])
                {
                    maxAllowedWatter.Enqueue(new Point(0, j), heightMap[0][j]);
                    used[0, j] = true;
                }

                if (!used[rowNum - 1, j])
                {
                    maxAllowedWatter.Enqueue(new Point(rowNum - 1, j), heightMap[rowNum - 1][j]);
                    used[rowNum - 1, j] = true;
                }
            }

            // Add the left and right boundaries.
            // Corners already added above are skipped.
            for (int i = 0; i < rowNum; ++i)
            {
                if (!used[i, 0])
                {
                    maxAllowedWatter.Enqueue(new Point(i, 0), heightMap[i][0]);
                    used[i, 0] = true;
                }

                if (!used[i, colNum - 1])
                {
                    maxAllowedWatter.Enqueue( new Point(i, colNum - 1), heightMap[i][colNum - 1]);
                    used[i, colNum - 1] = true;
                }
            }

            return maxAllowedWatter;
        }
    }
    
    private readonly record struct Point(int X, int Y);
}