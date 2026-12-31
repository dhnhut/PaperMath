using PaperMath.Core;

namespace PaperMath.ReadingTest;

internal static class MakeCommand
{
    public static int Run(string folder, int count)
    {
        if (count is < 1 or > 99)
        {
            Console.Error.WriteLine("The number of sheets must be from 1 to 99.");
            return 1;
        }

        Directory.CreateDirectory(folder);
        var sheets = Enumerable.Range(1, count).Select(Year5SheetMaker.Make).ToList();
        var worksheets = Path.Combine(folder, "worksheets.pdf");
        var answers = Path.Combine(folder, "answer-keys.pdf");
        SheetPdf.SaveWorksheets(sheets, worksheets);
        SheetPdf.SaveAnswerKeys(sheets, answers);
        Console.WriteLine($"Made {count} sheets: {worksheets} and {answers}");
        return 0;
    }
}
