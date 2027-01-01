using System.Globalization;

namespace PaperMath.Core;

/// <summary>
/// Makes Year 6 number sheets for the New Zealand curriculum. The same sheet number always gives the same sheet.
/// Year 6 in the 2026 curriculum: numbers to a million, adding and subtracting any whole numbers, multiplying by
/// a two-digit number (542 × 12), and dividing up to five digits by one digit with a remainder (1,283 ÷ 5).
/// </summary>
public static class Year6SheetMaker
{
    public const int QuestionsPerSheet = 16;

    public static Sheet Make(int sheetNumber)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sheetNumber, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(sheetNumber, 99);

#pragma warning disable CA5394 // Worksheets need repeatable numbers, not secret ones.
        var random = new Random(sheetNumber);
#pragma warning restore CA5394

        List<(Topic Topic, string Text, int[] Answers)> items =
        [
            DigitValue(random),
            RoundNumber(random),
            MoreOrLess(random),
            FromParts(random),
            Add(random, 10_000, 100_000),
            Add(random, 100_000, 500_000),
            Subtract(random, 10_000, 100_000),
            Subtract(random, 100_000, 1_000_000),
            Multiply(random, 1_000, 10_000, 3, 10),
            Multiply(random, 21, 100, 12, 60),
            Multiply(random, 101, 500, 11, 30),
            Multiply(random, 201, 1_000, 21, 100),
            Divide(random, 100, 1_000),
            Divide(random, 1_000, 10_000),
            Divide(random, 1_000, 10_000),
            Divide(random, 10_000, 90_000),
        ];

        var questions = items
            .Select((item, index) => new Question(index + 1, item.Topic, item.Text, item.Answers))
            .ToList();
        return new Sheet(string.Create(CultureInfo.InvariantCulture, $"Y6-{sheetNumber:00}"), questions);
    }

    private static (Topic, string, int[]) DigitValue(Random random)
    {
        // Six different digits, so that "the 7" can mean only one digit.
        var digits = Enumerable.Range(1, 9).OrderBy(_ => random.Next()).Take(6).ToArray();
        var number = digits.Aggregate(0, (total, digit) => (total * 10) + digit);
        var position = random.Next(0, 4);
        var value = digits[position] * (int)Math.Pow(10, 5 - position);
        return (Topic.PlaceValue, $"What is the {digits[position]} worth in {Format(number)}?", [value]);
    }

    private static (Topic, string, int[]) RoundNumber(Random random)
    {
        int[] places = [1_000, 10_000, 100_000];
        var place = places[random.Next(places.Length)];
        int number;
        do
        {
            number = random.Next(100_000, 1_000_000);
        }
        while (number % place == 0);

        var rounded = (number + (place / 2)) / place * place;
        return (Topic.PlaceValue, $"Round {Format(number)} to the nearest {Format(place)}.", [rounded]);
    }

    private static (Topic, string, int[]) MoreOrLess(Random random)
    {
        int[] steps = [1_000, 10_000, 100_000];
        var step = steps[random.Next(steps.Length)];
        var number = random.Next(200_000, 800_000);
        return random.Next(2) == 0
            ? (Topic.PlaceValue, $"What is {Format(step)} more than {Format(number)}?", [number + step])
            : (Topic.PlaceValue, $"What is {Format(step)} less than {Format(number)}?", [number - step]);
    }

    private static (Topic, string, int[]) FromParts(Random random)
    {
        var hundredThousands = random.Next(1, 10) * 100_000;
        var thousands = random.Next(1, 10) * 1_000;
        var tens = random.Next(1, 10) * 10;
        var ones = random.Next(1, 10);
        return (
            Topic.PlaceValue,
            $"{Format(hundredThousands)} + {Format(thousands)} + {tens} + {ones} =",
            [hundredThousands + thousands + tens + ones]);
    }

    private static (Topic, string, int[]) Add(Random random, int from, int to)
    {
        var first = random.Next(from, to);
        var second = random.Next(from, to);
        return (Topic.AdditionAndSubtraction, $"{Format(first)} + {Format(second)} =", [first + second]);
    }

    private static (Topic, string, int[]) Subtract(Random random, int from, int to)
    {
        var second = random.Next(from, to - from);
        var first = random.Next(second + (from / 10), to);
        return (Topic.AdditionAndSubtraction, $"{Format(first)} − {Format(second)} =", [first - second]);
    }

    private static (Topic, string, int[]) Multiply(Random random, int from, int to, int byFrom, int byTo)
    {
        var first = random.Next(from, to);
        var second = random.Next(byFrom, byTo);
        return (Topic.Multiplication, $"{Format(first)} × {second} =", [first * second]);
    }

    private static (Topic, string, int[]) Divide(Random random, int from, int to)
    {
        int number;
        int divisor;
        do
        {
            divisor = random.Next(3, 10);
            number = random.Next(from, to);
        }
        while (number % divisor == 0 || number / divisor >= 10_000); // The answer box has room for four digits.

        return (Topic.Division, $"{Format(number)} ÷ {divisor} =", [number / divisor, number % divisor]);
    }

    private static string Format(int number) => number.ToString("N0", CultureInfo.InvariantCulture);
}
