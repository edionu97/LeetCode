public sealed class MedianFinder
{
    private SegmentTreeNode? root;

    public void AddNum(int num)
    {
        this.root = IncrementNumCount(this.root, num, -100000, 100000);

        return;


        static SegmentTreeNode IncrementNumCount(SegmentTreeNode? node, int num, int min, int max)
        {
            // Build the node since we do not have it yet
            if (node is null)
            {
                node = new SegmentTreeNode
                {
                    ItemCount = 0,
                    Min = min,
                    Max = max
                };
            }

            // Increment number of items from [min, max] since num is between min and max
            ++node.ItemCount;

            // Leaf
            if (min == max)
            {
                return node;
            }

            int mid = node.Min + (int)(((long)node.Max - node.Min) >> 1);

            // Distribute num either in left or right subtree
            if (num <= mid)
            {
                node.Left = IncrementNumCount(node.Left, num, min, mid);
            }
            else
            {
                node.Right = IncrementNumCount(node.Right, num, mid + 1, max);
            }

            return node;
        }
    }

    public double FindMedian()
    {
        ArgumentNullException.ThrowIfNull(this.root, nameof(this.root));

        double value2 = FindNumberAfterElementCount(root.ItemCount >> 1, this.root);
        
        // Handle the even case in which we have two medians
        if(root.ItemCount % 2 == 0)
        {
            double value1 = FindNumberAfterElementCount((root.ItemCount >> 1) - 1, this.root);
            return (value1 + value2) / 2;
        }

        return value2;

        /// <summary>
        /// Finds the element that has exactly <paramref name="count"/> elements preceding it
        /// in the sorted sequence.
        /// </summary>
        /// <param name="count">
        /// The number of elements that must precede the element being searched for (zero-based).
        /// </param>
        /// <returns>The element at the specified position in sorted order.</returns>
        static int FindNumberAfterElementCount(int count, SegmentTreeNode node)
        {
            // A element has count items in front => its index is count + 1 (starting from 1)
            return FindItemByIndex(count + 1, node);

            static int FindItemByIndex(int index, SegmentTreeNode node)
            {
                // Stop at leaf level
                if (node.Min == node.Max)
                {
                    return node.Min;
                }

                // Check if in left side we have enough elements to satisfy the condition
                if (index <= node.Left?.ItemCount)
                {
                    return FindItemByIndex(index, node.Left);
                }

                return FindItemByIndex(index - (node.Left?.ItemCount ?? 0), node.Right!);
            }
        }
    }

    private sealed class SegmentTreeNode
    {
        public required int ItemCount { get; set; } = 0;

        public required int Min { get; init; }

        public required int Max { get; init; }

        public SegmentTreeNode? Left { get; set; }

        public SegmentTreeNode? Right { get; set; }
    }
}