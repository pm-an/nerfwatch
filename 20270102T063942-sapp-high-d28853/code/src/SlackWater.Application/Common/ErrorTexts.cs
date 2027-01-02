namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string PlanBreaksRules = "The plan breaks harbour rules.";
    public const string CallNotFound = "There is no call with this id.";
    public const string CallChanged = "The call has changed or is cancelled.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string Unstorable = "The text contains characters that cannot be stored.";
    public const string RepeatedCall = "A call appears more than once.";
    public const string PeriodTooLong = "The period is at most 31 days.";
}
