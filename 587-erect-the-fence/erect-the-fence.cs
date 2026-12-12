public class Solution
{
    /// <summary>
    /// Returns all points located on the boundary of the convex hull using Graham Scan.
    /// </summary>
    /// <param name="trees">The input points.</param>
    /// <returns>All boundary points of the convex hull.</returns>
    /// <remarks>
    /// Time Complexity: O(n log n), dominated by sorting the points by polar angle.
    /// Space Complexity: O(n), for storing the convex hull.
    /// The input array is sorted in-place to avoid allocating an additional array.
    /// </remarks>
    public int[][] OuterTrees(int[][] trees)
    {
        return new GrahamScan(trees).GetHullPoints();
    }

    private sealed class GrahamScan
    {
        private readonly int[][] points;

        public GrahamScan(int[][] input)
        {
            if (input.Length == 0)
            {
                points = [];
                return;
            }

            // Reuse the input array to avoid allocating an additional array.
            points = input;

            // Select the leftmost point, breaking ties by the lowest Y coordinate.
            // This guarantees that all other points lie in the same half-plane
            // relative to the pivot.
            int[] a = GetPivot();

            // Sort points by polar angle around the pivot.
            // For collinear points, process them in increasing distance order.
            Array.Sort(points, (b, c) =>
            {
                long crossProduct = CrossProduct(a, b, c);
                
                // B has a smaller polar angle than C.
                if (crossProduct > 0) 
                {
                    return -1;
                }
                
                 // B has a greater polar angle than C.
                if (crossProduct < 0) 
                {
                    return 1;
                }

                long ab = GetSquaredDistance(a, b);
                long ac = GetSquaredDistance(a, c);

                return ab.CompareTo(ac);
            });

            return;

            int[] GetPivot()
            {
                int[] pivot = input[0];

                for (int i = 1; i < input.Length; ++i)
                {
                    if (CompareLexicographically(input[i], pivot) < 0)
                    {
                        pivot = input[i];
                    }
                }

                return pivot;

                // Compares points by X coordinate, then by Y coordinate.
                static int CompareLexicographically(int[] a, int[] b)
                {
                    int comparison = a[0].CompareTo(b[0]);

                    return comparison != 0 ? comparison : a[1].CompareTo(b[1]);
                }
            }
        }

        public int[][] GetHullPoints()
        {
            if (points.Length <= 2)
            {
                return points;
            }

            // Reverse the points sharing the maximum polar angle.
            // This ensures that collinear points on the final hull edge
            // are processed from the farthest to the nearest.
            ReverseCollinearPointsOnFinalEdge();

            // Use the hull array as a stack to construct the convex hull.
            int[][] hull = new int[points.Length][];
            int count = 0;

            hull[count++] = points[0];
            hull[count++] = points[1];

            for (int i = 2; i < points.Length; ++i)
            {
                // Remove points that create a clockwise turn.
                // Collinear points are retained because they belong to the boundary.
                while (count > 1 && CrossProduct(hull[count - 2], hull[count - 1], points[i]) < 0)
                {
                    --count;
                }

                hull[count++] = points[i];
            }

            // Resize the result only when some input points were excluded.
            if (count != hull.Length)
            {
                Array.Resize(ref hull, count);
            }

            return hull;
            
            void ReverseCollinearPointsOnFinalEdge()
            {
                int i = points.Length - 2;

                // Find the beginning of the final group of points collinear with the pivot.
                while (i > 0 && CrossProduct(points[0], points[i], points[i + 1]) == 0)
                {
                    --i;
                }

                // Reverse the final group to preserve all boundary points.
                Array.Reverse(points, i + 1, points.Length - i - 1);
            }    
        }

        /// <summary>
        /// Computes the 2D cross product of vectors AB and AC.
        /// Positive: counterclockwise turn.
        /// Negative: clockwise turn.
        /// Zero: collinear points.
        /// </summary>
        private static long CrossProduct(int[] a, int[] b, int[] c)
        {
            return ((long)b[0] - a[0]) * ((long)c[1] - a[1]) - ((long)b[1] - a[1]) * ((long)c[0] - a[0]);
        }

        /// <summary>
        /// Computes the squared Euclidean distance between two points.
        /// Avoids calculating the square root.
        /// </summary>
        private static long GetSquaredDistance(int[] a, int[] b)
        {
            long dx = (long)a[0] - b[0];
            long dy = (long)a[1] - b[1];

            return dx * dx + dy * dy;
        }
    }
}
