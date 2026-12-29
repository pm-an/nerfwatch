namespace SlackWater.Application.Common;

public static class Messages
{
    public const string InvalidInput = "The request is not valid.";
    public const string UnknownCall = "There is no such call.";
    public const string UnknownBerth = "There is no berth with that code.";
    public const string StaleRevision = "The call was changed by someone else.";
    public const string CancelledCall = "The call is cancelled.";
    public const string RulesBroken = "The plan breaks harbour rules.";
    public const string DuplicateCall = "A call appears more than once.";
    public const string UnstorableText = "The text holds characters that cannot be stored.";
    public const string PeriodTooLong = "The period is longer than 31 days.";
}
