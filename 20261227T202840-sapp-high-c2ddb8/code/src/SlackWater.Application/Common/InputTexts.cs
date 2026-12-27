namespace SlackWater.Application.Common;

internal static class InputTexts
{
    public const string UnknownBerth = "The harbour has no berth with this code.";
    public const string NullCharacter = "The text contains a character that cannot be stored.";
    public const string PeriodOrder = "The period must start before it ends.";
    public const string PeriodTooLong = "The period is at most 31 days.";
    public const string SameCallTwice = "A day plan has at most one stay for each call.";

    public static string TooLong(int characters) => $"The text is at most {characters} characters.";
}
