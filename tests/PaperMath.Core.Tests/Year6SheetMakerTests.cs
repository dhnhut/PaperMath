using System.Globalization;
using System.Text.RegularExpressions;

namespace PaperMath.Core.Tests;

public partial class Year6SheetMakerTests
{
    private static readonly List<Question> All =
        [.. Enumerable.Range(1, 99).SelectMany(number => Year6SheetMaker.Make(number).Questions)];

    [Fact]
    public void Same_number_gives_the_same_sheet()
    {
        var first = Year6SheetMaker.Make(7);
        var second = Year6SheetMaker.Make(7);

        Assert.Equal("Y6-07", first.Id);
        Assert.Equal(first.Questions.Select(q => q.Text), second.Questions.Select(q => q.Text));
    }

    [Fact]
    public void Every_sheet_has_four_questions_for_each_topic()
    {
        foreach (var number in Enumerable.Range(1, 99))
        {
            var sheet = Year6SheetMaker.Make(number);
            Assert.Equal(Year6SheetMaker.QuestionsPerSheet, sheet.Questions.Count);
            Assert.All(sheet.Questions.GroupBy(q => q.Topic), topic => Assert.Equal(4, topic.Count()));
        }
    }

    // Works out each answer again from the printed text, so a wrong answer key cannot pass.
    [Fact]
    public void Answers_match_the_printed_question()
    {
        Assert.All(All, question =>
        {
            var numbers = NumberPattern().Matches(question.Text)
                .Select(match => int.Parse(match.Value, NumberStyles.AllowThousands, CultureInfo.InvariantCulture))
                .ToArray();
            int[] expected = question.Text switch
            {
                var text when text.StartsWith("What is the ", StringComparison.Ordinal) =>
                    [int.Parse(numbers[0] + new string('0', DigitsAfter(numbers[1], numbers[0])), CultureInfo.InvariantCulture)],
                var text when text.StartsWith("Round ", StringComparison.Ordinal) =>
                    [(int)(Math.Round((decimal)numbers[0] / numbers[1], MidpointRounding.AwayFromZero) * numbers[1])],
                var text when text.Contains(" more than ", StringComparison.Ordinal) => [numbers[1] + numbers[0]],
                var text when text.Contains(" less than ", StringComparison.Ordinal) => [numbers[1] - numbers[0]],
                var text when text.Contains('+', StringComparison.Ordinal) => [numbers.Sum()],
                var text when text.Contains('−', StringComparison.Ordinal) => [numbers[0] - numbers[1]],
                var text when text.Contains('×', StringComparison.Ordinal) => [numbers[0] * numbers[1]],
                var text when text.Contains('÷', StringComparison.Ordinal) => [numbers[0] / numbers[1], numbers[0] % numbers[1]],
                _ => throw new InvalidOperationException($"Unknown question: {question.Text}"),
            };
            Assert.Equal(expected, question.Answers);
        });
    }

    [Fact]
    public void Numbers_stay_inside_Year_6_limits()
    {
        Assert.All(All, question => Assert.All(question.Answers, answer => Assert.InRange(answer, 0, 1_000_000)));
        Assert.All(All.Where(q => q.Topic == Topic.Division), q =>
        {
            Assert.InRange(q.Answers[0], 1, 9_999);
            Assert.InRange(q.Answers[1], 1, 8);
        });
    }

    private static int DigitsAfter(int number, int digit)
    {
        var text = number.ToString(CultureInfo.InvariantCulture);
        return text.Length - 1 - text.IndexOf((char)('0' + digit), StringComparison.Ordinal);
    }

    [GeneratedRegex(@"\d[\d,]*")]
    private static partial Regex NumberPattern();
}
