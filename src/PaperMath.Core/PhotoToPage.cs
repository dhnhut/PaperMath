namespace PaperMath.Core;

/// <summary>
/// Turns a position on a photo into a position on the paper. It uses four known points, so the photo
/// can be turned, tilted or taken from an angle.
/// </summary>
public sealed class PhotoToPage
{
    private readonly double[] _h;

    private PhotoToPage(double[] h) => _h = h;

    public static PhotoToPage FromFourPoints(IReadOnlyList<(Point Photo, Point Page)> pairs)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        if (pairs.Count != 4)
        {
            throw new ArgumentException("Exactly four points are needed.", nameof(pairs));
        }

        // A perspective change has eight unknown numbers. Each point gives two equations.
        var rows = new double[8][];
        for (var i = 0; i < 4; i++)
        {
            var ((x, y), (u, v)) = pairs[i];
            rows[i * 2] = [x, y, 1, 0, 0, 0, -u * x, -u * y, u];
            rows[(i * 2) + 1] = [0, 0, 0, x, y, 1, -v * x, -v * y, v];
        }

        return new PhotoToPage(Solve(rows));
    }

    public Point Map(Point photo)
    {
        var (x, y) = photo;
        var w = (_h[6] * x) + (_h[7] * y) + 1;
        return new Point(
            ((_h[0] * x) + (_h[1] * y) + _h[2]) / w,
            ((_h[3] * x) + (_h[4] * y) + _h[5]) / w);
    }

    // Gauss-Jordan elimination. Each row holds eight factors and the result.
    private static double[] Solve(double[][] rows)
    {
        const int size = 8;
        for (var column = 0; column < size; column++)
        {
            var best = column;
            for (var row = column + 1; row < size; row++)
            {
                if (Math.Abs(rows[row][column]) > Math.Abs(rows[best][column]))
                {
                    best = row;
                }
            }

            (rows[column], rows[best]) = (rows[best], rows[column]);
            var pivot = rows[column][column];
            if (Math.Abs(pivot) < 1e-12)
            {
                throw new ArgumentException("The four points must not be on one line.");
            }

            for (var k = column; k <= size; k++)
            {
                rows[column][k] /= pivot;
            }

            for (var row = 0; row < size; row++)
            {
                if (row == column)
                {
                    continue;
                }

                var factor = rows[row][column];
                for (var k = column; k <= size; k++)
                {
                    rows[row][k] -= factor * rows[column][k];
                }
            }
        }

        return [.. rows.Select(row => row[size])];
    }
}
