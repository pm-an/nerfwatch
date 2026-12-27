namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string UnknownCall = "There is no such call.";
    public const string StaleRevision = "The call has changed since it was read.";
    public const string CallCancelled = "The call is cancelled.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string ControlCharacter = "The text must not contain the null character.";
    public const string StartBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period must be at most 31 days.";
    public const string SameCallTwice = "A call may appear only once.";
    public const string EmptyStay = "A stay must not be null.";
    public const string NotATime = "The value is not an ISO 8601 time.";
}
