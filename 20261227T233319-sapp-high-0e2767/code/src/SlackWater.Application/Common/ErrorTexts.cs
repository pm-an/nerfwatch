namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string EndNotAfterStart = "The start must come before the end.";
    public const string PeriodTooLong = "The period is longer than 31 days.";
    public const string UnknownBerth = "The harbour has no berth with this code.";
    public const string UnsupportedTime = "The time is too far in the past or the future.";
    public const string UnsupportedText = "The text contains a character that cannot be stored.";
    public const string RepeatedCall = "A call may appear only once.";
    public const string MissingStay = "A stay is missing.";
}
