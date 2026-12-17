
using System.Runtime.InteropServices;

public class Solution
{
    public int MaxPoints(int[][] points)
    {
        Dictionary<Line, HashSet<int>> pointsOnSameLine = [];

        int maxPoints = 1;

        for (int i = 0; i < points.Length; ++i)
        {
            for (int j = i + 1; j < points.Length; ++j)
            {
                // Get the line created by these two points
                Line line = Line.BuildFromPoints(points[i], points[j]);

                // Get all point indices currently on that line
                ref HashSet<int>? linePoints =
                    ref CollectionsMarshal.GetValueRefOrAddDefault(
                        pointsOnSameLine, line, out _);

                // Add the indices of both points
                linePoints ??= [];
                linePoints.Add(i);
                linePoints.Add(j);

                // Update the maximum number of points on a line
                maxPoints = Math.Max(maxPoints, linePoints.Count);
            }
        }

        return maxPoints;
    }

    /// <summary>
    /// Represents a line in normalized general form: Ax + By + C = 0.
    /// </summary>
    private readonly record struct Line(long A, long B, long C)
    {
        public static Line BuildFromPoints(int[] p, int[] q)
        {
            // Derive the line equation using the determinant.
            long a = (long)p[1] - q[1];
            long b = (long)q[0] - p[0];
            long c = (long)p[0] * q[1] - (long)q[0] * p[1];

            // Reduce the coefficients using their greatest common divisor.
            long gcd = Gcd(Gcd(a, b), c);

            // Normalize the sign so equivalent lines have identical coefficients.
            long sign = a != 0 ? (a < 0 ? -1 : 1) : (b < 0 ? -1 : 1);

            return new Line(a / gcd * sign, b / gcd * sign, c / gcd * sign);

            static long Gcd(long a, long b)
            {
                a = Math.Abs(a);
                b = Math.Abs(b);

                if(a == 1 || b == 1)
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
}
