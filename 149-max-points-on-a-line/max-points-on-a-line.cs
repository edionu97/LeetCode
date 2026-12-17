using System.Runtime.InteropServices;

public class Solution 
{
    public int MaxPoints(int[][] points)
    {
        Point[] pts = [.. points.Select(x => (Point)x)];

        Dictionary<Line, HashSet<Point>> pointsOnSameLine = [];

        int maxPoints = 1;

        for (int i = 0; i < pts.Length; ++i)
        {
            for (int j = i + 1; j < pts.Length; ++j)
            {
                // Get the line created by those two points
                Line line = Line.BuildFromPoints(pts[i], pts[j]);

                // Get all the points that are currently on that line
                ref HashSet<Point>? linePoints = ref CollectionsMarshal.GetValueRefOrAddDefault(pointsOnSameLine, line, out _);

                // Add these two points on current line
                linePoints ??= [];
                linePoints.Add(pts[i]);
                linePoints.Add(pts[j]);

                // Compute the max number of points
                maxPoints = Math.Max(maxPoints, linePoints.Count);
            }
        }

        return maxPoints;
    }


    /// <summary>
    /// Represents a line in normalized general form: Ax + By + C = 0.
    /// </summary>
    private readonly record struct Line
    {
        /// <summary>
        /// Gets the value of A representing the coeficient of X variable.
        /// </summary>
        public readonly long A { get; private init; }

        /// <summary>
        /// Gets the value of B representing the coeficient of Y variable.
        /// </summary>
        public readonly long B { get; private init; }

        /// <summary>
        /// Gets the value of C representing the constant term of the equation.
        /// </summary>
        public readonly long C { get; private init; }

        public static Line BuildFromPoints(Point p, Point q)
        {
            // Use the determinant to derive the line equation: Ax + By + C = 0.
            // A = y1 - y2
            // B = x2 - x1
            // C = x1 * y2 - x2 * y1
            long a = (long)p.Y - q.Y;
            long b = (long)q.X - p.X;
            long c = (long)p.X * q.Y - (long)q.X * p.Y;

            // Find the greatest common divisor of all coefficients so that the equation can be reduced to its simplest form.
            long coef = Gcd(Gcd(a, b), c);

            // Normalize the sign to ensure that equivalent lines always have the same coefficient representation.
            // The first non-zero coefficient between A and B must be positive.
            long sign = a != 0 ? (a < 0 ? -1 : 1) : (b < 0 ? -1 : 1);

            // Simplify the coefficients by dividing them by their GCD.
            return new Line
            {
                A = a / coef * sign,
                B = b / coef * sign,
                C = c / coef * sign
            };

            static long Gcd(long a, long b)
            {
                a = Math.Abs(a);
                b = Math.Abs(b);

                if (a == 1 || b == 1)
                {
                    return 1;
                }

                while (b != 0)
                {
                    long r = a % b;
                    a = b;
                    b = r;
                }

                return a;
            }
        }
    }

    /// <summary>
    /// Represents a 2D point with integer X and Y coordinates.
    /// </summary>
    private readonly record struct Point(int X, int Y)
    {
        public static implicit operator Point(int[] array)
        {
            return new Point(array[0], array[1]);
        }
    }
}