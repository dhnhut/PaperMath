namespace PaperMath.Core;

public enum Topic
{
    PlaceValue,
    AdditionAndSubtraction,
    Multiplication,
    Division,
}

/// <summary>One question on a sheet. A division question has two answers: the quotient and the remainder.</summary>
public sealed record Question(int Number, Topic Topic, string Text, IReadOnlyList<int> Answers);

public sealed record Sheet(string Id, IReadOnlyList<Question> Questions);
