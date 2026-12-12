public class Solution
{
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

            points = input;

            int[] a = GetPivot();

            Array.Sort(points, (b, c) =>
            {
                long crossProduct = CrossProduct(a, b, c);

                if (crossProduct > 0) 
                {
                    return -1;
                }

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
            }
        }

        public int[][] GetHullPoints()
        {
            if (points.Length <= 2)
            {
                return points;
            }

            ReverseCollinearPointsOnFinalEdge();

            int[][] hull = new int[points.Length][];
            int count = 0;

            hull[count++] = points[0];
            hull[count++] = points[1];

            for (int i = 2; i < points.Length; ++i)
            {
                while (count > 1 && CrossProduct(hull[count - 2], hull[count - 1], points[i]) < 0)
                {
                    --count;
                }

                hull[count++] = points[i];
            }

            if (count != hull.Length)
            {
                Array.Resize(ref hull, count);
            }

            return hull;
            
            void ReverseCollinearPointsOnFinalEdge()
            {
                if (points.Length <= 2)
                {
                    return;
                }

                int i = points.Length - 2;

                while (i > 0 && CrossProduct(points[0], points[i], points[i + 1]) == 0)
                {
                    --i;
                }

                Array.Reverse(points, i + 1, points.Length - i - 1);
            }    
        }

        private static int CompareLexicographically(int[] a, int[] b)
        {
            int comparison = a[0].CompareTo(b[0]);

            return comparison != 0
                ? comparison
                : a[1].CompareTo(b[1]);
        }

        private static long CrossProduct(int[] a, int[] b, int[] c)
        {
            return ((long)b[0] - a[0]) * ((long)c[1] - a[1])
                - ((long)b[1] - a[1]) * ((long)c[0] - a[0]);
        }

        private static long GetSquaredDistance(int[] a, int[] b)
        {
            long dx = (long)a[0] - b[0];
            long dy = (long)a[1] - b[1];

            return dx * dx + dy * dy;
        }
    }
}

