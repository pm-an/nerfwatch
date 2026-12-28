namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string Invalid = "The request is not valid.";
    public const string UnknownCall = "There is no such call.";
    public const string StaleCall = "The call changed or is cancelled.";
    public const string BrokenRules = "The plan breaks harbour rules.";
    public const string UnknownBerth = "There is no such berth.";
    public const string UnstorableText = "The text contains characters that cannot be stored.";
    public const string StartNotBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period is longer than 31 days.";
    public const string CallTwice = "A call appears more than once.";
}
