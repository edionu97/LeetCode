public class Solution 
{
    private static readonly int[] Dx = [-1, 1, 0, 0];

    private static readonly int[] Dy = [0, 0, -1, 1];

    public int ShortestPathAllKeys(string[] grid)
    {
        // Extract the starting position and the key metadata (coordinates and compressed indices).
        // Coordinate compression maps the key domain from [a-z] to [0, K), where K is the number of keys.
        var (startPosition, keyMetadata, keyCount) = GetStartingPointAndKeyCoordinates(grid);

        // Keep the min number of moves.
        int lowestMoves = int.MaxValue;

        // Reuse a single visited array across all BFS executions.
        // Each BFS gets a unique ID, allowing visited cells to be identified without clearing the array.
        int[] visited = new int[grid.Length * grid[0].Length];
        int bfsId = 0;

        // Find all keys that are initially accessible from the starting position.
        // Run a BFS from each key to the starting position, allowing traversal only through empty cells.
        // Each queue entry stores the key coordinates, its shortest distance from the start, and a bitmask representing the collected keys.
        Queue<(PositionWithDistance Key, int KeyMask)> keyQueue =
            GetAccessibleKeysFromStart(startPosition, keyMetadata, grid, visited, ref bfsId);

        int[,] minimumCosts = new int[visited.Length, 1 << keyCount];

        // Explore the states to find the shortest path that collects all keys,
        // allowing traversal through locks whose corresponding keys have been collected.
        while (keyQueue.Count > 0)
        {
            var (key, keyMask) = keyQueue.Dequeue();

            int positionIndex = key.Position.X * grid[0].Length + key.Position.Y;
            int previousCost = minimumCosts[positionIndex, keyMask];

            // Skip this state if an equal or cheaper path to the same position with the same collected keys was already found.
            if (previousCost != 0 && previousCost <= key.Distance)
            {
                continue;
            }

            minimumCosts[positionIndex, keyMask] = key.Distance;

            // Update the minimum distance if all keys have been collected.
            if (keyMask == (1 << keyCount) - 1)
            {
                lowestMoves = Math.Min(lowestMoves, key.Distance);
            }

            // Prune this state if its current cost cannot improve the best solution found so far.
            // All movement costs are positive, so any continuation would be an equal or greater cost.
            if (key.Distance >= lowestMoves)
            {
                continue;
            }

            EnqueueAccessibleKeysFromCurrentKey(
                key, keyMask, grid, keyMetadata, keyQueue, visited, ref bfsId);
        }

        return lowestMoves == int.MaxValue ? -1 : lowestMoves;
    }

    /// <summary>
    /// Finds all uncollected keys reachable from the current key position using BFS.
    /// Traverses empty cells, the starting position, previously collected keys, and
    /// locks whose corresponding keys have already been collected.
    /// Each newly discovered key produces a new state containing its position,
    /// the accumulated distance, and the updated collected-key bitmask.
    /// </summary>
    /// <param name="key">The current key position and the distance accumulated so far.</param>
    /// <param name="collectedKeys">The bitmask representing the keys already collected.</param>
    /// <param name="grid">The grid in which the search is performed.</param>
    /// <param name="keyMetadata">An array mapping each key to its position and compressed index.</param>
    /// <param name="keyQueue">The queue containing states to be explored.</param>
    /// <param name="visited">The shared array used to track visited cells across BFS executions.</param>
    /// <param name="bfsId">The ID assigned to the current BFS execution.</param>
    static void EnqueueAccessibleKeysFromCurrentKey(
        PositionWithDistance key,
        int collectedKeys,
        string[] grid,
        KeyMetadata[] keyMetadata,
        Queue<(PositionWithDistance Key, int KeyMask)> keyQueue,
        int[] visited,
        ref int bfsId)
    {
        int columns = grid[0].Length;

        // Assign a unique ID to this BFS execution.
        int currentBfsId = ++bfsId;

        visited[key.Position.X * columns + key.Position.Y] = currentBfsId;

        Queue<PositionWithDistance> queue = new([key]);

        while (queue.Count > 0)
        {
            var (position, cost) = queue.Dequeue();

            // When an uncollected key is reached, create a new state for it.
            if (IsNewKey(grid[position.X][position.Y]))
            {
                // Store the new key's position and the accumulated path cost.
                PositionWithDistance newKeyDistance = new(position, cost);

                // Update the collected keys mask with the newly discovered key.
                int newCollectedKeys =
                    collectedKeys | 1 << keyMetadata[grid[position.X][position.Y] - 'a'].Index;

                // Enqueue the new state directly.
                keyQueue.Enqueue((newKeyDistance, newCollectedKeys));

                // Do not expand through this key; it will be explored in its own BFS.
                continue;
            }

            for (int k = 0; k < Dx.Length; ++k)
            {
                Position newPosition = new(position.X + Dx[k], position.Y + Dy[k]);

                // Ignore cells outside the grid boundaries or cells already visited in this BFS.
                if (IsOutsideGrid(newPosition, grid))
                {
                    continue;
                }

                int newPositionIndex = newPosition.X * columns + newPosition.Y;

                if (visited[newPositionIndex] == currentBfsId)
                {
                    continue;
                }

                // Ignore walls.
                if (grid[newPosition.X][newPosition.Y] == '#')
                {
                    continue;
                }

                // Ignore locks whose corresponding keys have not been collected.
                if (IsLockedLock(grid[newPosition.X][newPosition.Y]))
                {
                    continue;
                }

                // Mark the position as visited in the current BFS.
                visited[newPositionIndex] = currentBfsId;

                // Enqueue the position with the updated path cost.
                queue.Enqueue(new PositionWithDistance(newPosition, cost + 1));
            }
        }

        bool IsLockedLock(char @lock)
        {
            if (char.IsUpper(@lock))
            {
                // Get the key corresponding to this lock.
                char lockKey = char.ToLower(@lock);

                // Retrieve the corresponding key index.
                int keyIdx = keyMetadata[lockKey - 'a'].Index;

                return (collectedKeys & (1 << keyIdx)) == 0;
            }

            return false;
        }

        bool IsNewKey(char key)
        {
            if (char.IsLower(key))
            {
                // Retrieve the corresponding key index.
                int keyIdx = keyMetadata[key - 'a'].Index;

                return (collectedKeys & (1 << keyIdx)) == 0;
            }

            return false;
        }
    }

    /// <summary>
    /// Extracts the starting position and key metadata from the grid.
    /// Assigns each key a unique compressed index based on its row-major occurrence,
    /// allowing the keys to be represented efficiently using a bitmask.
    /// </summary>
    /// <param name="grid">The grid to scan for the starting position and keys.</param>
    /// <returns>
    /// A tuple containing the starting position (@), an array mapping each key
    /// to its position and compressed index, and the total number of keys.
    /// </returns>
    static (Position, KeyMetadata[], int) GetStartingPointAndKeyCoordinates(string[] grid)
    {
        Position startPosition = new();

        KeyMetadata[] keyMetadata = new KeyMetadata[26];

        for (int i = 0; i < keyMetadata.Length; ++i)
        {
            keyMetadata[i] = new KeyMetadata(default, -1);
        }

        int keyCount = 0;

        for (int i = 0; i < grid.Length; ++i)
        {
            for (int j = 0; j < grid[i].Length; ++j)
            {
                // Start point.
                if (grid[i][j] == '@')
                {
                    startPosition = new Position(i, j);
                    continue;
                }

                // Key.
                if (char.IsLower(grid[i][j]))
                {
                    keyMetadata[grid[i][j] - 'a'] =
                        new KeyMetadata(new Position(i, j), keyCount++);
                }
            }
        }

        return (startPosition, keyMetadata, keyCount);
    }

    /// <summary>
    /// Finds all keys that are initially reachable from the starting position (@),
    /// using only empty cells as traversable paths.
    /// Each reachable key is added to the queue with its shortest distance from the start
    /// and a bitmask representing the collected key.
    /// </summary>
    /// <param name="startPosition">The initial position (@) in the grid.</param>
    /// <param name="keyMetadata">The positions and compressed indices of all keys in the grid.</param>
    /// <param name="grid">The grid in which the paths are searched.</param>
    /// <param name="visited">The shared array used to track visited cells across BFS executions.</param>
    /// <param name="bfsId">The ID assigned to each BFS execution.</param>
    /// <returns>
    /// A queue containing each initially reachable key, its shortest distance from the start,
    /// and its corresponding collected-key bitmask.
    /// </returns>
    private static Queue<(PositionWithDistance, int)> GetAccessibleKeysFromStart(
        Position startPosition,
        KeyMetadata[] keyMetadata,
        string[] grid,
        int[] visited,
        ref int bfsId)
    {
        Queue<(PositionWithDistance, int)> keyQueue = [];

        foreach (var (keyCoordinates, keyIndex) in keyMetadata)
        {
            if (keyIndex == -1)
            {
                continue;
            }

            // Assign a unique ID to this BFS execution.
            int currentBfsId = ++bfsId;

            if (!TryNavigateToStart(keyCoordinates, currentBfsId, out int distance))
            {
                continue;
            }

            keyQueue.Enqueue((new PositionWithDistance(keyCoordinates, distance), 1 << keyIndex));
        }

        return keyQueue;

        /*
         * Performs a BFS from a key to the starting position (@),
         * computing the shortest distance using only empty cells.
         */
        bool TryNavigateToStart(Position keyCoord, int currentBfsId, out int distance)
        {
            distance = int.MaxValue;

            int columns = grid[0].Length;

            visited[keyCoord.X * columns + keyCoord.Y] = currentBfsId;

            Queue<PositionWithDistance> queue =
                new([new PositionWithDistance(keyCoord, 0)]);

            while (queue.Count > 0)
            {
                var (cell, cost) = queue.Dequeue();

                // The starting position has been reached, so the shortest distance is found.
                if (startPosition == cell)
                {
                    distance = cost;
                    return true;
                }

                for (int k = 0; k < Dx.Length; ++k)
                {
                    Position newCell = new(cell.X + Dx[k], cell.Y + Dy[k]);

                    // Ignore cells outside the grid boundaries or cells already visited in this BFS.
                    if (IsOutsideGrid(newCell, grid))
                    {
                        continue;
                    }

                    int newCellIndex = newCell.X * columns + newCell.Y;

                    if (visited[newCellIndex] == currentBfsId)
                    {
                        continue;
                    }

                    // Only empty cells and the starting position are traversable.
                    if (grid[newCell.X][newCell.Y] != '.' && newCell != startPosition)
                    {
                        continue;
                    }

                    // Mark the position as visited in the current BFS.
                    visited[newCellIndex] = currentBfsId;

                    // Enqueue the position with the updated distance.
                    queue.Enqueue(new PositionWithDistance(newCell, cost + 1));
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Determines whether the specified position is outside the grid boundaries.
    /// </summary>
    /// <param name="position">The grid position to validate.</param>
    /// <param name="grid">The grid whose boundaries are used for validation.</param>
    /// <returns><see langword="true"/> if the position is outside the grid; otherwise, <see langword="false"/>.</returns>
    private static bool IsOutsideGrid(Position position, string[] grid) =>
        position.X < 0 || position.Y < 0 ||
        position.X >= grid.Length || position.Y >= grid[0].Length;

    /// <summary>
    /// Represents a grid position together with the distance required to reach it.
    /// </summary>
    private readonly record struct PositionWithDistance(Position Position, int Distance);

    /// <summary>
    /// Stores the metadata associated with a key, including its grid position and compressed index.
    /// </summary>
    private readonly record struct KeyMetadata(Position Position, int Index);

    /// <summary>
    /// Represents a position in the grid using row and column coordinates.
    /// </summary>
    private readonly record struct Position(int X, int Y)
    {
        public Position() : this(-1, -1)
        {
        }
    }
}