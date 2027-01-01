namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string UnknownCall = "There is no call with this id.";
    public const string StaleCall = "The call was changed or cancelled. Read it again.";
    public const string RulesBroken = "The plan breaks harbour rules.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string RepeatedCall = "A call may appear only once.";
    public const string UnsupportedTime = "The time must be between the years 1000 and 9000.";
    public const string UnstorableText = "The text holds characters that cannot be stored.";
    public const string StartBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period is at most 31 days.";
}
