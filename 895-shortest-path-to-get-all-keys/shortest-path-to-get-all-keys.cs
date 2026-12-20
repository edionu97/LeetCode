
public class Solution 
{
    private static readonly int[] Dx = [-1, 1, 0, 0];

    private static readonly int[] Dy = [0, 0, -1, 1];

    public int ShortestPathAllKeys(string[] grid)
    {
        var (startPosition, keyMetadata) = GetStartingPointAndKeyCoordinates(grid);

        int lowestMoves = int.MaxValue;

        Queue<(PositionWithDistance Key, int KeyMask)> keyQueue =
            GetAccessibleKeysFromStart(startPosition, keyMetadata.Values, grid);

        Dictionary<(Position Position, int KeyMask), int> minimumCosts = [];

        while (keyQueue.Count > 0)
        {
            var (key, keyMask) = keyQueue.Dequeue();

            var state = (key.Position, keyMask);

            if (minimumCosts.TryGetValue(state, out int previousCost) &&
                previousCost <= key.Distance)
            {
                continue;
            }

            minimumCosts[state] = key.Distance;

            if (keyMask == (1 << keyMetadata.Count) - 1)
            {
                lowestMoves = Math.Min(lowestMoves, key.Distance);
            }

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

    static IEnumerable<(PositionWithDistance, int)> GetAccessibleKeysFromCurrentKey(
        PositionWithDistance key,
        int collectedKeys,
        string[] grid,
        Dictionary<char, KeyMetadata> keyMetadata)
    {
        int columns = grid[0].Length;

        bool[] used = new bool[grid.Length * columns];
        used[key.Position.X * columns + key.Position.Y] = true;

        Queue<PositionWithDistance> queue = new([key]);

        while (queue.Count > 0)
        {
            var (position, cost) = queue.Dequeue();

            if (IsNewKey(grid[position.X][position.Y]))
            {
                PositionWithDistance newKeyDistance = new(position, cost);

                int newCollectedKeys =
                    collectedKeys | 1 << keyMetadata[grid[position.X][position.Y]].Index;

                yield return (newKeyDistance, newCollectedKeys);

                continue;
            }

            for (int k = 0; k < Dx.Length; ++k)
            {
                Position newPosition = new(position.X + Dx[k], position.Y + Dy[k]);

                if (IsOutsideGrid(newPosition, grid))
                {
                    continue;
                }

                int newPositionIndex = newPosition.X * columns + newPosition.Y;

                if (used[newPositionIndex])
                {
                    continue;
                }

                if (grid[newPosition.X][newPosition.Y] == '#')
                {
                    continue;
                }

                if (IsLockedLock(grid[newPosition.X][newPosition.Y]))
                {
                    continue;
                }

                used[newPositionIndex] = true;

                queue.Enqueue(new PositionWithDistance(newPosition, cost + 1));
            }
        }

        yield break;

        bool IsLockedLock(char @lock)
        {
            if (char.IsUpper(@lock))
            {
                char lockKey = char.ToLower(@lock);
                int keyIdx = keyMetadata[lockKey].Index;

                return (collectedKeys & (1 << keyIdx)) == 0;
            }

            return false;
        }

        bool IsNewKey(char key)
        {
            if (char.IsLower(key))
            {
                int keyIdx = keyMetadata[key].Index;

                return (collectedKeys & (1 << keyIdx)) == 0;
            }

            return false;
        }
    }

    static (Position, Dictionary<char, KeyMetadata>) GetStartingPointAndKeyCoordinates(string[] grid)
    {
        Position startPosition = new();

        Dictionary<char, KeyMetadata> keyMetadata = [];

        for (int i = 0; i < grid.Length; ++i)
        {
            for (int j = 0; j < grid[i].Length; ++j)
            {
                if (grid[i][j] == '@')
                {
                    startPosition = new Position(i, j);
                    continue;
                }

                if (char.IsLower(grid[i][j]))
                {
                    keyMetadata[grid[i][j]] =
                        new KeyMetadata(new Position(i, j), keyMetadata.Count);
                }
            }
        }

        return (startPosition, keyMetadata);
    }

    private static Queue<(PositionWithDistance, int)> GetAccessibleKeysFromStart(
        Position startPosition,
        IEnumerable<KeyMetadata> keyMetadata,
        string[] grid)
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

        bool TryNavigateToStart(Position keyCoord, out int distance)
        {
            distance = int.MaxValue;

            int columns = grid[0].Length;

            bool[] used = new bool[grid.Length * columns];
            used[keyCoord.X * columns + keyCoord.Y] = true;

            Queue<PositionWithDistance> queue =
                new([new PositionWithDistance(keyCoord, 0)]);

            while (queue.Count > 0)
            {
                var (cell, cost) = queue.Dequeue();

                if (startPosition == cell)
                {
                    distance = cost;
                    return true;
                }

                for (int k = 0; k < Dx.Length; ++k)
                {
                    Position newCell = new(cell.X + Dx[k], cell.Y + Dy[k]);

                    if (IsOutsideGrid(newCell, grid))
                    {
                        continue;
                    }

                    int newCellIndex = newCell.X * columns + newCell.Y;

                    if (used[newCellIndex])
                    {
                        continue;
                    }

                    if (grid[newCell.X][newCell.Y] != '.' && newCell != startPosition)
                    {
                        continue;
                    }

                    used[newCellIndex] = true;

                    queue.Enqueue(new PositionWithDistance(newCell, cost + 1));
                }
            }

            return false;
        }
    }

    private static bool IsOutsideGrid(Position position, string[] grid) =>
        position.X < 0 || position.Y < 0 ||
        position.X >= grid.Length || position.Y >= grid[0].Length;

    private readonly record struct PositionWithDistance(Position Position, int Distance);

    private readonly record struct KeyMetadata(Position Position, int Index);

    private readonly record struct Position(int X, int Y)
    {
        public Position() : this(-1, -1)
        {
        }
    }
}
