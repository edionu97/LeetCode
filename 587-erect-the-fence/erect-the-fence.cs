public class Solution 
{
    public int[][] OuterTrees(int[][] trees)
    {
        GrahamScan scan = new([.. trees.Select(x => (Point)x)]);

        IReadOnlyCollection<Point> hull = scan.GetHullPoints();

        return [.. hull.Select(x => (int[])x)];
    }
}

/// <summary>
/// Constructs a convex hull using the Graham Scan algorithm.
/// </summary>
internal sealed class GrahamScan
{
    /// <summary>
    /// Stores the distinct input points sorted by polar angle relative to the pivot.
    /// </summary>
    private readonly Point[] points = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="GrahamScan"/> class.
    /// </summary>
    /// <param name="points">The points to use for constructing the convex hull.</param>
    public GrahamScan(IReadOnlyList<Point> points)
    {
        if (points.Count <= 0)
        {
            return;
        }

        // Select the leftmost point, breaking ties by the lowest Y coordinate.
        Point a = points[0];
        for (int i = 1; i < points.Count; ++i)
        {
            if (a > points[i])
            {
                a = points[i];
            }
        }

        /// <summary>
        /// Compares points by their polar angle relative to the pivot,
        /// using squared distance as a tie-breaker for collinear points.
        /// </summary>
        Comparer<Point> polarAngleComparer = Comparer<Point>.Create((Point b, Point c) =>
        {
            // Determine the relative orientation of vectors AB and AC.
            long crossProduct = Point.CrossProduct(a, b, c);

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

            // Collinear points: sort by increasing distance from the pivot.
            long ab = Point.GetSquaredDistance(a, b);
            long ac = Point.GetSquaredDistance(a, c);

            return ab.CompareTo(ac);
        });

        this.points = [.. points.Distinct().OrderBy(x => x, polarAngleComparer)];
    }

    /// <summary>
    /// Gets the points forming the convex hull according to the specified mode.
    /// </summary>
    /// <param name="hullType">Specifies which points should be included in the convex hull.</param>
    /// <returns>A collection of points belonging to the convex hull.</returns>
    public IReadOnlyCollection<Point> GetHullPoints()
    {
        // When we have 0, 1, 2 distinct points => that is the answer
        if (points.Length <= 2)
        {
            return points;
        }

        // Since we allow coliniar points, we need to ensure that on final hull edge we travese them in desc order
        ReverseCollinearPointsOnFinalEdge();

        // Store the hull points
        List<Point> hullPoints = [points[0], points[1]];

        // Iterate the points ordered by polar angle
        for (int i = 2; i < points.Length; ++i)
        {
            // Remove the last hull point while the turn violates the selected hull mode.
            while (hullPoints.Count > 1 && Point.CrossProduct(hullPoints[^2], hullPoints[^1], points[i]) < 0)
            {
                hullPoints.RemoveAt(hullPoints.Count - 1);
            }

            hullPoints.Add(points[i]);
        }

        return hullPoints;

        /// <summary>
        /// Reverses the final group of collinear points to preserve all boundary points.
        /// </summary>
        void ReverseCollinearPointsOnFinalEdge()
        {
            int i = points.Length - 2;

            while (i > 0 && Point.CrossProduct(points[0], points[i], points[i + 1]) == 0)
            {
                --i;
            }

            Array.Reverse(points, i + 1, points.Length - (i + 1));
        }
    }
}

/// <summary>
/// Represents a point in a two-dimensional integer coordinate system.
/// </summary>
/// <param name="X">The horizontal coordinate.</param>
/// <param name="Y">The vertical coordinate.</param>
internal readonly record struct Point(int X, int Y)
{
    /// <summary>
    /// Determines whether the first point precedes the second point
    /// in lexicographical order, comparing X coordinates first and Y coordinates second.
    /// </summary>
    public static bool operator <(Point a, Point b)
    {
        if (a.X < b.X)
        {
            return true;
        }

        if (a.X == b.X && a.Y < b.Y)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Determines whether the first point follows the second point
    /// in lexicographical order, comparing X coordinates first and Y coordinates second.
    /// </summary>
    public static bool operator >(Point a, Point b)
    {
        if (a.X > b.X)
        {
            return true;
        }

        if (a.X == b.X && a.Y > b.Y)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Converts an integer array containing two coordinates into a point.
    /// </summary>
    /// <param name="array">An array where the first element represents X and the second represents Y.</param>
    /// <returns>A point with the specified coordinates.</returns>
    public static implicit operator Point(int[] array) => new(array[0], array[1]);

    /// <summary>
    /// Implicitly converts a point to an array containing its X and Y coordinates.
    /// </summary>
    /// <param name="p">The point to convert.</param>
    public static implicit operator int[](Point p) => [p.X, p.Y];

    /// <summary>
    /// Computes the squared Euclidean distance between two points.
    /// </summary>
    /// <remarks>
    /// Avoids calculating the square root, making it suitable for distance comparisons.
    /// </remarks>
    /// <param name="a">The first point.</param>
    /// <param name="b">The second point.</param>
    /// <returns>The squared Euclidean distance between the points.</returns>
    public static long GetSquaredDistance(Point a, Point b)
    {
        long dx = (long)a.X - b.X;
        long dy = (long)a.Y - b.Y;

        return dx * dx + dy * dy;
    }

    /// <summary>
    /// Computes the cross product of vectors AB and AC.
    /// </summary>
    /// <remarks>
    /// The sign of the result indicates the orientation of the three points:
    /// <list type="bullet">
    /// <item><description>Positive: counterclockwise turn.</description></item>
    /// <item><description>Negative: clockwise turn.</description></item>
    /// <item><description>Zero: the points are collinear.</description></item>
    /// </list>
    /// </remarks>
    /// <param name="a">The origin point of both vectors.</param>
    /// <param name="b">The endpoint of the first vector.</param>
    /// <param name="c">The endpoint of the second vector.</param>
    /// <returns>The signed cross product of vectors AB and AC.</returns>
    public static long CrossProduct(Point a, Point b, Point c)
    {
        return ((long)b.X - a.X) * ((long)c.Y - a.Y) - ((long)b.Y - a.Y) * ((long)c.X - a.X);
    }
}