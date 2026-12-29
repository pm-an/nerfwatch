namespace SlackWater.Application.Common;

public static class Messages
{
    public const string InvalidInput = "The input is not valid.";
    public const string UnknownCall = "There is no call with this id.";
    public const string StaleCall = "The call is cancelled or was changed since this revision.";
    public const string RulesBroken = "The plan breaks harbour rules.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string CharacterNotAllowed = "The text must not contain the null character.";
    public const string DuplicateCall = "A call appears more than once.";
    public const string MissingStay = "A stay must not be null.";
    public const string MissingTime = "An ISO 8601 time is required.";
    public const string StartNotBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period must be at most 31 days.";
}
