namespace SlackWater.Application.Results;

public static class ErrorTexts
{
    public const string InvalidInput = "The input is not valid.";
    public const string CallNotFound = "There is no such call.";
    public const string StaleRevision = "The call has changed since it was read.";
    public const string CallCancelled = "The call is cancelled.";
    public const string RulesBroken = "The plan breaks harbour rules.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string NulCharacter = "The text must not contain the NUL character.";
    public const string StartNotBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period must be at most 31 days.";
    public const string CallTwice = "Each call may appear only once.";
}
