using System.Globalization;
using PaperMath.Core;
using QRCoder;
using SkiaSharp;

namespace PaperMath.ReadingTest;

/// <summary>Draws the sheets as black and white A4 pages. All positions come from <see cref="SheetLayout"/>.</summary>
internal static class SheetPdf
{
    private const float PointsPerMillimetre = 72f / 25.4f;

    private static readonly SKColor Ink = SKColors.Black;
    private static readonly SKColor Quiet = new(90, 90, 90);
    private static readonly SKTypeface Medium = LoadFont("Nunito-500.ttf");
    private static readonly SKTypeface ExtraBold = LoadFont("Nunito-800.ttf");

    private enum Align
    {
        Left,
        Centre,
        Right,
    }

    public static void SaveWorksheets(IReadOnlyList<Sheet> sheets, string path)
    {
        using var document = SKDocument.CreatePdf(path, new SKDocumentPdfMetadata { Title = "PaperMath Year 6 worksheets" });
        foreach (var sheet in sheets)
        {
            DrawWorksheet(NewPage(document), sheet);
            document.EndPage();
        }

        document.Close();
    }

    public static void SaveAnswerKeys(IReadOnlyList<Sheet> sheets, string path)
    {
        const int sheetsPerPage = 4;
        using var document = SKDocument.CreatePdf(path, new SKDocumentPdfMetadata { Title = "PaperMath Year 6 answer keys" });
        foreach (var group in sheets.Chunk(sheetsPerPage))
        {
            var page = NewPage(document);
            for (var i = 0; i < group.Length; i++)
            {
                DrawAnswerKey(page, group[i], 14 + (i * 68));
            }

            document.EndPage();
        }

        document.Close();
    }

    // The page is scaled, so all drawing below uses millimetres.
    private static SKCanvas NewPage(SKDocument document)
    {
        var page = document.BeginPage(
            (float)SheetLayout.PageWidth * PointsPerMillimetre,
            (float)SheetLayout.PageHeight * PointsPerMillimetre);
        page.Scale(PointsPerMillimetre);
        return page;
    }

    private static void DrawWorksheet(SKCanvas page, Sheet sheet)
    {
        foreach (var corner in Enum.GetValues<Corner>())
        {
            DrawCode(page, SheetLayout.CodeText(sheet.Id, corner), SheetLayout.CodeBox(corner));
        }

        Text(page, "PaperMath", 17, bold: true, Ink, new Box(30, 9, 150, 8), Align.Centre);
        Text(page, $"Year 6 number practice  ·  Sheet {sheet.Id}", 10, bold: false, Quiet, new Box(30, 17, 150, 5), Align.Centre);
        Text(page, "Write each answer inside its box. Use the empty space or the back for working.", 10, bold: false, Quiet, new Box(30, 22, 150, 5), Align.Centre);

        foreach (var question in sheet.Questions)
        {
            DrawQuestion(page, question);
        }

        Text(page, "For the parent: take the photo from above, in good light.", 9, bold: false, Quiet, new Box(30, 275, 150, 5), Align.Centre);
        Text(page, "All four square codes must be in the photo. Please do not write a name on this page.", 9, bold: false, Quiet, new Box(30, 280, 150, 5), Align.Centre);
    }

    private static void DrawQuestion(SKCanvas page, Question question)
    {
        var cell = SheetLayout.CellBox(question.Number);
        DrawBorder(page, cell, new SKColor(204, 204, 204), 0.2f);
        Text(page, question.Number.ToString(CultureInfo.InvariantCulture), 11, bold: true, Quiet, new Box(cell.X + 2.5, cell.Y + 2, 7, 6), Align.Left);
        Text(page, question.Text, 12.5f, bold: false, Ink, new Box(cell.X + 9.5, cell.Y + 1.6, cell.Width - 11, 7), Align.Left);

        var boxes = SheetLayout.AnswerBoxes(question);
        foreach (var box in boxes)
        {
            DrawBorder(page, box, Ink, 0.35f);
        }

        if (boxes.Count == 2)
        {
            var gap = new Box(boxes[0].X + boxes[0].Width, boxes[0].Y, boxes[1].X - boxes[0].X - boxes[0].Width, boxes[0].Height);
            Text(page, "r", 13, bold: false, Ink, gap, Align.Centre);
        }
    }

    private static void DrawAnswerKey(SKCanvas page, Sheet sheet, double top)
    {
        const int rows = 8;
        Text(page, $"Answers for sheet {sheet.Id}", 13, bold: true, Ink, new Box(16, top, 170, 7), Align.Left);
        foreach (var question in sheet.Questions)
        {
            var index = question.Number - 1;
            var x = 16 + (index / rows * 92);
            var y = top + 9 + (index % rows * 6.4);
            var answers = string.Join(" r ", question.Answers.Select(answer => answer.ToString("N0", CultureInfo.InvariantCulture)));
            Text(page, $"{question.Number}.", 10, bold: false, Quiet, new Box(x, y, 8, 6), Align.Left);
            Text(page, question.Text, 9.5f, bold: false, Quiet, new Box(x + 7, y, 62, 6), Align.Left);
            Text(page, answers, 10, bold: true, Ink, new Box(x + 68, y, 20, 6), Align.Right);
        }
    }

    private static void DrawCode(SKCanvas page, string text, Box box)
    {
        using var data = QRCodeGenerator.GenerateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var modules = data.ModuleMatrix;

        // QRCoder adds an empty border of four squares. The margin of the page is already empty.
        const int border = 4;
        var size = modules.Count - (border * 2);
        var step = box.Width / size;
        using var paint = new SKPaint { Color = Ink, IsAntialias = false };
        for (var row = 0; row < size; row++)
        {
            for (var column = 0; column < size; column++)
            {
                if (modules[row + border][column + border])
                {
                    page.DrawRect(Rect(new Box(box.X + (column * step), box.Y + (row * step), step * 1.02, step * 1.02)), paint);
                }
            }
        }
    }

    private static void DrawBorder(SKCanvas page, Box box, SKColor color, float width)
    {
        using var paint = new SKPaint { Color = color, IsStroke = true, StrokeWidth = width };
        page.DrawRect(Rect(box), paint);
    }

    // The size is in points, as in a word processor. The text is in the middle of the box from top to bottom.
    private static void Text(SKCanvas page, string text, float size, bool bold, SKColor color, Box box, Align align)
    {
        using var font = new SKFont(bold ? ExtraBold : Medium, size / PointsPerMillimetre)
        {
            // Without these, the letter spaces are rounded to whole millimetres.
            Subpixel = true,
            LinearMetrics = true,
            Hinting = SKFontHinting.None,
        };
        using var paint = new SKPaint { Color = color, IsAntialias = true };
        var (x, skAlign) = align switch
        {
            Align.Left => (box.X, SKTextAlign.Left),
            Align.Centre => (box.Centre.X, SKTextAlign.Center),
            Align.Right => (box.X + box.Width, SKTextAlign.Right),
            _ => throw new ArgumentOutOfRangeException(nameof(align)),
        };
        if (font.MeasureText(text) > box.Width)
        {
            throw new InvalidOperationException($"This text is too long for its space: {text}");
        }

        var baseline = (float)box.Centre.Y + (font.Metrics.CapHeight / 2);
        page.DrawText(text, (float)x, baseline, skAlign, font, paint);
    }

    private static SKRect Rect(Box box) =>
        SKRect.Create((float)box.X, (float)box.Y, (float)box.Width, (float)box.Height);

    private static SKTypeface LoadFont(string name)
    {
        using var stream = typeof(SheetPdf).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The font {name} is missing.");
        return SKTypeface.FromStream(stream);
    }
}
