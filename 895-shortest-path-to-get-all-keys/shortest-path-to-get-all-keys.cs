public class Solution 
{
    private static readonly int[] Dx = [-1, 1, 0, 0];

    private static readonly int[] Dy = [0, 0, -1, 1];

    public int ShortestPathAllKeys(string[] grid)
    {
        // Extract the starting position and the key metadata (coordinates and compressed indices).
        // Coordinate compression maps the key domain from [a-z] to [0, K), where K is the number of keys.
        var (startPosition, keyMetadata) = GetStartingPointAndKeyCoordinates(grid);

        // Keep the min number of moves
        int lowestMoves = int.MaxValue;

        // Find all keys that are initially accessible from the starting position.
        // Run a BFS from each key to the starting position, allowing traversal only through empty cells.
        // Each queue entry stores the key coordinates, its shortest distance from the start, and a bitmask representing the collected keys.
        Queue<(PositionWithDistance Key, int KeyMask)> keyQueue = GetAccessibleKeysFromStart(startPosition, keyMetadata.Values, grid);

        // Stores the minimum cost for each (position, collected keys) configuration.
        Dictionary<(Position Position, int KeyMask), int> minimumCosts = [];

        while (keyQueue.Count > 0)
        {
            var (key, keyMask) = keyQueue.Dequeue();

            var state = (key.Position, keyMask);

            // Skip this state if a better or equal path has already been found.
            if (minimumCosts.TryGetValue(state, out int previousCost) && previousCost <= key.Distance)
            {
                continue;
            }

            minimumCosts[state] = key.Distance;

            // Update the minimum distance if all keys have been collected.
            if (keyMask == (1 << keyMetadata.Count) - 1)
            {
                lowestMoves = Math.Min(lowestMoves, key.Distance);
            }

            // Prune this state if its current cost cannot improve the best solution found so far.
            if (key.Distance >= lowestMoves)
            {
                continue;
            }

            foreach (var item in GetAccessibleKeysFromCurrentKey(key, keyMask, grid, keyMetadata))
            {
                keyQueue.Enqueue(item);
            }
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
    /// <param name="keyMetadata">A mapping of each key to its position and compressed index.</param>
    /// <returns>
    /// An enumeration of reachable uncollected keys, each paired with its updated
    /// collected-key bitmask and shortest accumulated distance.
    /// </returns>
    static IEnumerable<(PositionWithDistance, int)> GetAccessibleKeysFromCurrentKey(
        PositionWithDistance key,
        int collectedKeys,
        string[] grid,
        Dictionary<char, KeyMetadata> keyMetadata)
    {
        HashSet<Position> used = [key.Position];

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
                int newCollectedKeys = collectedKeys | 1 << keyMetadata[grid[position.X][position.Y]].Index;

                yield return (newKeyDistance, newCollectedKeys);

                // Do not expand through this key; it will be explored in its own BFS.
                continue;
            }

            for (int k = 0; k < Dx.Length; ++k)
            {
                Position newPosition = new(position.X + Dx[k], position.Y + Dy[k]);

                // Ignore cells outside the grid boundaries or cells already visited.
                if (IsOutsideGrid(newPosition, grid) || used.Contains(newPosition))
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

                // Mark the position as visited.
                used.Add(newPosition);

                // Enqueue the position with the updated path cost.
                queue.Enqueue(new PositionWithDistance(newPosition, cost + 1));
            }
        }

        yield break;

        bool IsLockedLock(char @lock)
        {
            if (char.IsUpper(@lock))
            {
                // Get the key corresponding to this lock.
                char lockKey = char.ToLower(@lock);

                // Retrieve the corresponding key index.
                int keyIdx = keyMetadata[lockKey].Index;

                return (collectedKeys & (1 << keyIdx)) == 0;
            }

            return false;
        }

        bool IsNewKey(char key)
        {
            if (char.IsLower(key))
            {
                // Retrieve the corresponding key index.
                int keyIdx = keyMetadata[key].Index;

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
    /// A tuple containing the starting position (@) and a dictionary mapping each key
    /// to its position and compressed index.
    /// </returns>
    static (Position, Dictionary<char, KeyMetadata>) GetStartingPointAndKeyCoordinates(string[] grid)
    {
        Position startPosition = new();

        Dictionary<char, KeyMetadata> keyMetadata = [];

        for (int i = 0; i < grid.Length; ++i)
        {
            for (int j = 0; j < grid[i].Length; ++j)
            {
                // Start point 
                if (grid[i][j] == '@')
                {
                    startPosition = new Position(i, j);
                    continue;
                }

                // Key
                if (char.IsLower(grid[i][j]))
                {
                    keyMetadata[grid[i][j]] = new KeyMetadata(new Position(i, j), keyMetadata.Count);
                }
            }
        }

        return (startPosition, keyMetadata);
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
    /// <returns>
    /// A queue containing each initially reachable key, its shortest distance from the start,
    /// and its corresponding collected-key bitmask.
    /// </returns>
    private static Queue<(PositionWithDistance, int)> GetAccessibleKeysFromStart(Position startPosition, IEnumerable<KeyMetadata> keyMetadata, string[] grid)
    {
        Queue<(PositionWithDistance, int)> keyQueue = [];

        foreach (var (keyCoordinates, keyIndex) in keyMetadata)
        {
            if (!TryNavigateToStart(keyCoordinates, out int distance))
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
        bool TryNavigateToStart(Position keyCoord, out int distance)
        {
            distance = int.MaxValue;

            Queue<PositionWithDistance> queue = new([new PositionWithDistance(keyCoord, 0)]);

            HashSet<Position> used = [keyCoord];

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

                    // Ignore cells outside the grid boundaries or cells already visited.
                    if (IsOutsideGrid(newCell, grid) || used.Contains(newCell))
                    {
                        continue;
                    }

                    // Only empty cells and the starting position are traversable.
                    if (grid[newCell.X][newCell.Y] != '.' && newCell != startPosition)
                    {
                        continue;
                    }

                    // Mark the position as visited.
                    used.Add(newCell);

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
        position.X < 0 || position.Y < 0 
        || position.X >= grid.Length || position.Y >= grid[0].Length;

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