using PaperMath.ReadingTest;

return args switch
{
    ["make", var folder] => MakeCommand.Run(folder, 20),
    ["make", var folder, var count] when int.TryParse(count, out var sheets) => MakeCommand.Run(folder, sheets),
    ["read", var folder] => await ReadCommand.RunAsync(folder),
    ["score", var file] => ScoreCommand.Run(file),
    _ => ShowHelp(),
};

static int ShowHelp()
{
    Console.WriteLine("""
        PaperMath reading test

          make <folder> [count]   Make worksheets and answer keys as PDF files (20 sheets if you give no count)
          read <folder>           Send the photos in this folder to Azure and write results.csv
          score <results.csv>     Show how many answers were read correctly
        """);
    return 1;
}
