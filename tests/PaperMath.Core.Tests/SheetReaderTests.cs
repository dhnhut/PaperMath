namespace PaperMath.Core.Tests;

public class SheetReaderTests
{
    private static readonly Sheet Sheet = Year6SheetMaker.Make(3);

    // A photo taken from an angle, and turned on its side.
    private static Point Photograph(Point page)
    {
        var w = 1 + (0.0006 * page.X) - (0.0004 * page.Y);
        return new Point(
            (3200 - (11.5 * page.Y) + (0.7 * page.X)) / w,
            (150 + (12.1 * page.X) + (0.4 * page.Y)) / w);
    }

    private static List<PhotoCode> Codes(string sheetId) =>
        [.. Enum.GetValues<Corner>().Select(corner =>
            new PhotoCode(SheetLayout.CodeText(sheetId, corner), Photograph(SheetLayout.CodeBox(corner).Centre)))];

    [Fact]
    public void Reads_every_box_from_a_turned_photo_taken_from_an_angle()
    {
        var words = Sheet.Questions.SelectMany(question =>
            SheetLayout.AnswerBoxes(question).Select((box, part) =>
                new PhotoWord($"{question.Answers[part]:N0}", Photograph(box.Centre), 0.9)));

        var page = SheetReader.FindPage(Codes(Sheet.Id));
        Assert.NotNull(page);
        var answers = SheetReader.ReadAnswers(Sheet, page.Value.Map, words);

        Assert.Equal("Y6-03", page.Value.SheetId);
        Assert.Equal(20, answers.Count);
        Assert.All(answers, answer => Assert.Equal($"{answer.CorrectAnswer}", answer.Digits));
    }

    [Fact]
    public void Joins_words_from_left_to_right_and_keeps_the_lowest_confidence()
    {
        var box = SheetLayout.AnswerBoxes(Sheet.Questions[0])[0];
        PhotoWord[] words =
        [
            new("456", Photograph(new Point(box.X + 25, box.Centre.Y)), 0.95),
            new("12", Photograph(new Point(box.X + 10, box.Centre.Y)), 0.6),
        ];

        var page = SheetReader.FindPage(Codes(Sheet.Id));
        var answer = SheetReader.ReadAnswers(Sheet, page!.Value.Map, words)[0];

        Assert.Equal("12456", answer.Digits);
        Assert.Equal(0.6, answer.Confidence);
    }

    [Fact]
    public void Ignores_working_outside_the_boxes()
    {
        var cell = SheetLayout.CellBox(1);
        PhotoWord[] words = [new("77", Photograph(new Point(cell.X + 15, cell.Y + 20)), 0.9)];

        var page = SheetReader.FindPage(Codes(Sheet.Id));
        var answers = SheetReader.ReadAnswers(Sheet, page!.Value.Map, words);

        Assert.All(answers, answer => Assert.Empty(answer.RawText));
    }

    [Fact]
    public void Refuses_a_photo_with_a_missing_corner_or_two_sheets()
    {
        Assert.Null(SheetReader.FindPage(Codes("Y6-03").Skip(1)));
        Assert.Null(SheetReader.FindPage(Codes("Y6-03").Concat(Codes("Y6-04"))));
    }

    [Fact]
    public void Everything_on_the_sheet_fits_without_overlap()
    {
        var boxes = Sheet.Questions.SelectMany(SheetLayout.AnswerBoxes).ToList();
        var codes = Enum.GetValues<Corner>().Select(SheetLayout.CodeBox).ToList();

        Assert.All(Sheet.Questions, question =>
        {
            var cell = SheetLayout.CellBox(question.Number);
            Assert.All(codes, code => Assert.False(Overlap(cell, code)));
            Assert.All(SheetLayout.AnswerBoxes(question), box => Assert.True(cell.Contains(box.Centre)));
        });
        for (var i = 0; i < boxes.Count; i++)
        {
            Assert.All(boxes.Skip(i + 1), other => Assert.False(Overlap(boxes[i], other)));
        }
    }

    [Theory]
    [InlineData("12,345", "12345")]
    [InlineData(" 7 0 4 ", "704")]
    [InlineData("0", "0")]
    [InlineData("007", "7")]
    [InlineData("", "")]
    [InlineData("1O4", "")]
    [InlineData("12 r 3", "")]
    public void Keeps_only_clear_whole_numbers(string text, string expected) =>
        Assert.Equal(expected, AnswerText.ToDigits(text));

    private static bool Overlap(Box a, Box b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
