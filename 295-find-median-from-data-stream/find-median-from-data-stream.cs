
public sealed class MedianFinder
{
    private const int MinValue = -100000;
    private const int MaxValue = 100000;

    private long[] itemCounts = new long[16];
    private int[] left = new int[16];
    private int[] right = new int[16];

    // Index 0 is the root. Index -1 means that a child does not exist.
    private int nodeCount = 1;

    public MedianFinder()
    {
        Array.Fill(left, -1);
        Array.Fill(right, -1);
    }

    public void AddNum(int num)
    {
        int node = 0;
        int min = MinValue;
        int max = MaxValue;

        while (true)
        {
            itemCounts[node]++;

            if (min == max)
                return;

            int mid = min + (int)(((long)max - min) >> 1);

            if (num <= mid)
            {
                if (left[node] == -1)
                {
                    int child = CreateNode();
                    left[node] = child;
                }

                node = left[node];
                max = mid;
            }
            else
            {
                if (right[node] == -1)
                {
                    int child = CreateNode();
                    right[node] = child;
                }

                node = right[node];
                min = mid + 1;
            }
        }
    }

    public double FindMedian()
    {
        long count = itemCounts[0];

        if (count == 0)
            throw new InvalidOperationException("No elements have been added.");

        long upperRank = count / 2;

        int upper = FindNumberAfterElementCount(upperRank);

        if ((count & 1) != 0)
            return upper;

        int lower = FindNumberAfterElementCount(upperRank - 1);

        return ((long)lower + upper) / 2.0;
    }

    private int FindNumberAfterElementCount(long count)
    {
        // Convert zero-based rank to one-based index.
        long index = count + 1;

        int node = 0;
        int min = MinValue;
        int max = MaxValue;

        while (min != max)
        {
            int mid = min + (int)(((long)max - min) >> 1);

            int leftChild = left[node];
            long leftCount = leftChild == -1
                ? 0
                : itemCounts[leftChild];

            if (index <= leftCount)
            {
                node = leftChild;
                max = mid;
            }
            else
            {
                index -= leftCount;
                node = right[node];
                min = mid + 1;
            }
        }

        return min;
    }

    private int CreateNode()
    {
        if (nodeCount == itemCounts.Length)
        {
            int newCapacity = itemCounts.Length * 2;

            Array.Resize(ref itemCounts, newCapacity);
            Array.Resize(ref left, newCapacity);
            Array.Resize(ref right, newCapacity);
        }

        int index = nodeCount++;

        left[index] = -1;
        right[index] = -1;

        return index;
    }
}
