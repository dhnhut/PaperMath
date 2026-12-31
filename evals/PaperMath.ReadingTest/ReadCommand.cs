using System.Globalization;
using System.Text;
using Azure;
using Azure.AI.ContentUnderstanding;
using Azure.Identity;
using PaperMath.Core;

namespace PaperMath.ReadingTest;

internal static class ReadCommand
{
    // Plain text recognition. It also reads QR codes, and it needs no language model.
    private const string Analyzer = "prebuilt-read";

    private static readonly string[] PhotoTypes = [".jpg", ".jpeg", ".png", ".heic", ".heif"];

    public static async Task<int> RunAsync(string folder)
    {
        var endpoint = Environment.GetEnvironmentVariable("CONTENT_UNDERSTANDING_ENDPOINT");
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            Console.Error.WriteLine("Set CONTENT_UNDERSTANDING_ENDPOINT to the address of your Foundry resource first.");
            return 1;
        }

        var photos = Directory.EnumerateFiles(folder)
            .Where(file => PhotoTypes.Contains(Path.GetExtension(file).ToLowerInvariant()))
            .Order(StringComparer.Ordinal)
            .ToList();
        if (photos.Count == 0)
        {
            Console.Error.WriteLine($"There are no photos in {folder}.");
            return 1;
        }

        var client = new ContentUnderstandingClient(new Uri(endpoint), new DefaultAzureCredential());
        var csv = new StringBuilder(ResultRow.Header).AppendLine();
        var failed = 0;
        foreach (var photo in photos)
        {
            var name = Path.GetFileName(photo);
            var (codes, words) = await ReadPhotoAsync(client, photo);
            if (SheetReader.FindPage(codes) is not var (sheetId, map))
            {
                failed++;
                Console.WriteLine($"{name}: skipped, because the four corner codes of one sheet were not found");
                continue;
            }

            var sheet = Year5SheetMaker.Make(int.Parse(sheetId.AsSpan(3), CultureInfo.InvariantCulture));
            var answers = SheetReader.ReadAnswers(sheet, map, words);
            foreach (var answer in answers)
            {
                csv.AppendLine(ResultRow.From(name, sheet, answer).ToCsv());
            }

            Console.WriteLine($"{name}: sheet {sheetId}, found text in {answers.Count(answer => answer.RawText.Length > 0)} of {answers.Count} boxes");
        }

        var output = Path.Combine(folder, "results.csv");
        if (File.Exists(output))
        {
            // The old file may hold corrections that a person typed.
            File.Move(output, Path.Combine(folder, $"results-old-{DateTime.Now:yyyyMMdd-HHmmss}.csv"));
        }

        await File.WriteAllTextAsync(output, csv.ToString());
        Console.WriteLine($"Read {photos.Count - failed} of {photos.Count} photos. Results: {output}");
        return 0;
    }

    private static async Task<(List<PhotoCode> Codes, List<PhotoWord> Words)> ReadPhotoAsync(ContentUnderstandingClient client, string photo)
    {
        var data = BinaryData.FromBytes(await File.ReadAllBytesAsync(photo));
        var operation = await client.AnalyzeBinaryAsync(WaitUntil.Completed, Analyzer, data);
        var pages = operation.Value.Contents.OfType<DocumentContent>().SelectMany(content => content.Pages).ToList();

        var codes = pages
            .SelectMany(page => page.Barcodes)
            .Where(code => code.Source is not null)
            .Select(code => new PhotoCode(code.Value, Centre(code.Source)))
            .ToList();
        var words = pages
            .SelectMany(page => page.Words)
            .Where(word => word.Source is not null)
            .Select(word => new PhotoWord(word.Content, Centre(word.Source), word.Confidence ?? 0))
            .ToList();

        // The photo shows a child's handwriting, so do not leave the result in Azure.
        await client.DeleteResultAsync(operation.Id);
        return (codes, words);
    }

    private static Point Centre(string source)
    {
        var polygon = DocumentSource.Parse(source)[0].Polygon
            ?? throw new InvalidOperationException("The service gave no position for a word.");
        return new Point(polygon.Average(point => point.X), polygon.Average(point => point.Y));
    }
}
