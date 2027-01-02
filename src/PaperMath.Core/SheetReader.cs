namespace PaperMath.Core;

/// <summary>A word that the reading service found on a photo. The confidence goes from 0 to 1.</summary>
public sealed record PhotoWord(string Text, Point Centre, double Confidence);

public sealed record PhotoCode(string Text, Point Centre);

/// <summary>What the service read in one answer box. An empty text means that it found nothing.</summary>
public sealed record ReadAnswer(Question Question, int Part, string RawText, string Digits, double Confidence)
{
    public int CorrectAnswer => Question.Answers[Part];
}

public static class SheetReader
{
    private const double BoxMargin = 1.5;

    /// <summary>Finds the sheet number and the position of the paper. Returns null if a corner code is missing.</summary>
    public static (string SheetId, PhotoToPage Map)? FindPage(IEnumerable<PhotoCode> codes)
    {
        ArgumentNullException.ThrowIfNull(codes);
        var found = new Dictionary<string, Dictionary<Corner, Point>>();
        foreach (var code in codes)
        {
            if (SheetLayout.TryParseCode(code.Text, out var sheetId, out var corner))
            {
                found.TryAdd(sheetId, []);
                found[sheetId][corner] = code.Centre;
            }
        }

        // Two sheets in one photo would mix the answers, so only one sheet is accepted.
        if (found.Count != 1 || found.Single().Value.Count != 4)
        {
            return null;
        }

        var (id, corners) = found.Single();
        var pairs = corners.Select(pair => (pair.Value, SheetLayout.CodeBox(pair.Key).Centre)).ToList();
        return (id, PhotoToPage.FromFourPoints(pairs));
    }

    public static IReadOnlyList<ReadAnswer> ReadAnswers(Sheet sheet, PhotoToPage map, IEnumerable<PhotoWord> words)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(map);
        var placed = words.Select(word => (Word: word, Position: map.Map(word.Centre))).ToList();
        var answers = new List<ReadAnswer>();
        foreach (var question in sheet.Questions)
        {
            var boxes = SheetLayout.AnswerBoxes(question);
            for (var part = 0; part < boxes.Count; part++)
            {
                var inBox = placed
                    .Where(item => boxes[part].Contains(item.Position, BoxMargin))
                    .OrderBy(item => item.Position.X)
                    .Select(item => item.Word)
                    .ToList();
                var raw = string.Join(' ', inBox.Select(word => word.Text));
                var confidence = inBox.Count == 0 ? 0 : inBox.Min(word => word.Confidence);
                answers.Add(new ReadAnswer(question, part, raw, AnswerText.ToDigits(raw), confidence));
            }
        }

        return answers;
    }
}
