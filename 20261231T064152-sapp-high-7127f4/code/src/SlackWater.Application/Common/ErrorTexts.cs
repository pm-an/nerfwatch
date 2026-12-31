namespace SlackWater.Application.Common;

internal static class ErrorTexts
{
    public const string UnstorableText = "The text contains a character that cannot be stored.";
    public const string StartNotBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period is longer than 31 days.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string CallTwice = "A call may appear only once.";
}
