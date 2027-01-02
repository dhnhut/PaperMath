using System.Globalization;

namespace PaperMath.ReadingTest;

internal static class ScoreCommand
{
    private static readonly double[] Limits = [0, 0.5, 0.7, 0.8, 0.9, 0.95, 0.99];

    public static int Run(string file)
    {
        var lines = File.ReadAllLines(file).Where(line => !string.IsNullOrWhiteSpace(line)).ToList();
        if (lines.Count < 2 || lines[0].TrimStart('\uFEFF') != ResultRow.Header)
        {
            Console.Error.WriteLine("This is not a results.csv file with answers.");
            return 1;
        }

        var rows = lines.Skip(1).Select(ResultRow.Parse).ToList();
        Console.WriteLine($"Answer boxes: {rows.Count} on {rows.Select(row => row.Photo).Distinct().Count()} photos");
        Console.WriteLine($"Read correctly: {Share(rows.Count(row => row.IsReadCorrectly), rows.Count)}");
        foreach (var topic in rows.GroupBy(row => row.Topic))
        {
            Console.WriteLine($"  {topic.Key}: {Share(topic.Count(row => row.IsReadCorrectly), topic.Count())}");
        }

        Console.WriteLine();
        Console.WriteLine("If the app asks the parent about every answer below a confidence limit:");
        Console.WriteLine("  limit   asks the parent    wrong but not asked");
        foreach (var limit in Limits)
        {
            var asked = rows.Count(row => MustAsk(row, limit));
            var missed = rows.Count(row => !MustAsk(row, limit) && !row.IsReadCorrectly);
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"  {limit:0.00}    {Share(asked, rows.Count),-18} {Share(missed, rows.Count)}"));
        }

        return 0;
    }

    private static bool MustAsk(ResultRow row, double limit) => row.Read.Length == 0 || row.Confidence < limit;

    private static string Share(int part, int all) =>
        string.Create(CultureInfo.InvariantCulture, $"{part} of {all} ({(double)part / all:P1})");
}
