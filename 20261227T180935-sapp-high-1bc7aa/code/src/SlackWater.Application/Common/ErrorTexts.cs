namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string UnknownCall = "There is no call with this id.";
    public const string StaleRevision = "The call was changed after this revision.";
    public const string CallCancelled = "The call is cancelled.";
    public const string RulesBroken = "The plan breaks one or more rules of the harbour.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string UnsupportedCharacter = "The text contains a character that cannot be stored.";
    public const string StartNotBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period is too long.";
    public const string NoStays = "Give at least one stay.";
    public const string SameCallTwice = "A call can be in the plan only once.";
}
