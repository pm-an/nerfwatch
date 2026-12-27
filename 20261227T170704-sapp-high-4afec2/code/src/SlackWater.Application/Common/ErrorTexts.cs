namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string CallNotFound = "There is no such call.";
    public const string CallCancelled = "The call is cancelled.";
    public const string CallChanged = "The call was changed since it was read.";
    public const string UnknownBerth = "The harbour has no berth with this code.";
    public const string UnstorableText = "The text contains characters that cannot be stored.";
    public const string PeriodReversed = "The start must be before the end.";
    public const string PeriodTooLong = "The period may be at most 31 days.";
    public const string StaysMissing = "A day plan needs at least one stay.";
    public const string StayMissing = "A stay must not be empty.";
    public const string CallTwice = "A call may appear only once.";
}
