using System.Globalization;
using PaperMath.Core;

namespace PaperMath.ReadingTest;

/// <summary>
/// One answer box in results.csv. A person fills in <c>really_written</c> only when the reading is wrong.
/// </summary>
internal sealed record ResultRow(
    string Photo,
    string Sheet,
    int Question,
    int Part,
    string Topic,
    int CorrectAnswer,
    string Read,
    double Confidence,
    string RawText,
    string ReallyWritten)
{
    public const string Header = "photo,sheet,question,part,topic,correct_answer,read,confidence,raw_text,really_written";

    /// <summary>What a person types in really_written when the box on the paper is empty.</summary>
    public const string Nothing = "none";

    public bool IsReadCorrectly => ReallyWritten.Length == 0
        || (ReallyWritten.Equals(Nothing, StringComparison.OrdinalIgnoreCase)
            ? Read.Length == 0
            : AnswerText.ToDigits(ReallyWritten) == Read);

    public static ResultRow From(string photo, Sheet sheet, ReadAnswer answer) => new(
        photo,
        sheet.Id,
        answer.Question.Number,
        answer.Part + 1,
        answer.Question.Topic.ToString(),
        answer.CorrectAnswer,
        answer.Digits,
        answer.Confidence,
        answer.RawText,
        string.Empty);

    public string ToCsv() => string.Join(',', new[]
    {
        Quote(Photo),
        Sheet,
        Question.ToString(CultureInfo.InvariantCulture),
        Part.ToString(CultureInfo.InvariantCulture),
        Topic,
        CorrectAnswer.ToString(CultureInfo.InvariantCulture),
        Read,
        Confidence.ToString("0.000", CultureInfo.InvariantCulture),
        Quote(RawText),
        Quote(ReallyWritten),
    });

    public static ResultRow Parse(string line)
    {
        var cells = Split(line);
        if (cells.Count != 10)
        {
            throw new FormatException($"This line does not have 10 columns: {line}");
        }

        return new ResultRow(
            cells[0],
            cells[1],
            int.Parse(cells[2], CultureInfo.InvariantCulture),
            int.Parse(cells[3], CultureInfo.InvariantCulture),
            cells[4],
            int.Parse(cells[5], CultureInfo.InvariantCulture),
            cells[6],
            double.Parse(cells[7], CultureInfo.InvariantCulture),
            cells[8],
            cells[9].Trim());
    }

    private static string Quote(string text) =>
        text.AsSpan().ContainsAny(",\"\r\n") ? $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal).ReplaceLineEndings(" ")}\"" : text;

    private static List<string> Split(string line)
    {
        List<string> cells = [];
        var cell = new System.Text.StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted && c == '"' && i + 1 < line.Length && line[i + 1] == '"')
            {
                cell.Append('"');
                i++;
            }
            else if (c == '"')
            {
                quoted = !quoted;
            }
            else if (c == ',' && !quoted)
            {
                cells.Add(cell.ToString());
                cell.Clear();
            }
            else
            {
                cell.Append(c);
            }
        }

        cells.Add(cell.ToString());
        return cells;
    }
}
