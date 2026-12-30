namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string Invalid = "The request is not valid.";
    public const string UnknownCall = "There is no call with this id.";
    public const string Cancelled = "The call is cancelled.";
    public const string StaleRevision = "The call was changed by someone else.";
    public const string Rejected = "The plan breaks the rules of the harbour.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string RepeatedCall = "A call may appear only once.";
    public const string PeriodOrder = "The start must be before the end.";
    public const string PeriodLength = "The period may be at most 31 days.";
    public const string NullCharacter = "The text must not contain the null character.";
}
