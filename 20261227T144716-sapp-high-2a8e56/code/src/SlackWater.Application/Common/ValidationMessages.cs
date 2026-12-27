namespace SlackWater.Application.Common;

internal static class ValidationMessages
{
    public const string UnsupportedCharacter = "The text has a character that is not supported.";
    public const string StartNotBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period is longer than 31 days.";
    public const string MissingStay = "A stay is missing.";
    public const string SameCallTwice = "The same call has more than one stay.";
    public const string UnknownBerth = "There is no such berth.";
}
