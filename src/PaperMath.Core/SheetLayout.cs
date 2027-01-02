namespace PaperMath.Core;

/// <summary>A position in millimetres from the top-left corner of the paper, or in pixels on a photo.</summary>
public readonly record struct Point(double X, double Y);

public readonly record struct Box(double X, double Y, double Width, double Height)
{
    public Point Centre => new(X + (Width / 2), Y + (Height / 2));

    public bool Contains(Point point, double margin = 0) =>
        point.X >= X - margin
        && point.X <= X + Width + margin
        && point.Y >= Y - margin
        && point.Y <= Y + Height + margin;
}

public enum Corner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

/// <summary>
/// Where everything is on an A4 sheet, in millimetres. The printer and the reader both use this class,
/// so an answer box is always where the reader looks for it.
/// </summary>
public static class SheetLayout
{
    public const double PageWidth = 210;
    public const double PageHeight = 297;
    public const double CodeSize = 15;

    private const double CodeMargin = 9;
    private const double Left = 14;
    private const double Top = 30;
    private const double CellWidth = 91;
    private const double CellHeight = 30;
    private const int Rows = 8;

    public static Box CodeBox(Corner corner)
    {
        const double right = PageWidth - CodeMargin - CodeSize;
        const double bottom = PageHeight - CodeMargin - CodeSize;
        return corner switch
        {
            Corner.TopLeft => new Box(CodeMargin, CodeMargin, CodeSize, CodeSize),
            Corner.TopRight => new Box(right, CodeMargin, CodeSize, CodeSize),
            Corner.BottomLeft => new Box(CodeMargin, bottom, CodeSize, CodeSize),
            Corner.BottomRight => new Box(right, bottom, CodeSize, CodeSize),
            _ => throw new ArgumentOutOfRangeException(nameof(corner)),
        };
    }

    /// <summary>The area for one question: its text, space for working and its answer boxes.</summary>
    public static Box CellBox(int questionNumber)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(questionNumber, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(questionNumber, Rows * 2);
        var index = questionNumber - 1;
        return new Box(Left + (index / Rows * CellWidth), Top + (index % Rows * CellHeight), CellWidth, CellHeight);
    }

    public static IReadOnlyList<Box> AnswerBoxes(Question question)
    {
        ArgumentNullException.ThrowIfNull(question);
        const double height = 12;
        const double rightPadding = 3;
        var cell = CellBox(question.Number);
        var y = cell.Y + cell.Height - height - 2.5;
        var right = cell.X + cell.Width - rightPadding;
        return question.Answers.Count == 1
            ? [new Box(right - 40, y, 40, height)]
            : [new Box(right - 16 - 9 - 26, y, 26, height), new Box(right - 16, y, 16, height)];
    }

    public static string CodeText(string sheetId, Corner corner) => $"{sheetId}/{CornerCode(corner)}";

    public static bool TryParseCode(string text, out string sheetId, out Corner corner)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (var candidate in Enum.GetValues<Corner>())
        {
            var ending = "/" + CornerCode(candidate);
            if (text.StartsWith("Y6-", StringComparison.Ordinal) && text.EndsWith(ending, StringComparison.Ordinal))
            {
                sheetId = text[..^ending.Length];
                corner = candidate;
                return true;
            }
        }

        sheetId = string.Empty;
        corner = default;
        return false;
    }

    private static string CornerCode(Corner corner) => corner switch
    {
        Corner.TopLeft => "TL",
        Corner.TopRight => "TR",
        Corner.BottomLeft => "BL",
        Corner.BottomRight => "BR",
        _ => throw new ArgumentOutOfRangeException(nameof(corner)),
    };
}
