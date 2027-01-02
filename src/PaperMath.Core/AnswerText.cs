namespace PaperMath.Core;

public static class AnswerText
{
    /// <summary>
    /// Removes spaces and thousands commas, and leading zeros. If anything else is left, such as a letter,
    /// the result is empty, because a guess could give a wrong score.
    /// </summary>
    public static string ToDigits(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var kept = string.Concat(text.Where(c => !char.IsWhiteSpace(c) && c is not (',' or '.' or '\'')));
        if (kept.Length == 0 || !kept.All(char.IsAsciiDigit))
        {
            return string.Empty;
        }

        var trimmed = kept.TrimStart('0');
        return trimmed.Length == 0 ? "0" : trimmed;
    }
}
