namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string UnknownBerth = "There is no berth with this code.";
    public const string UnknownCall = "There is no call with this id.";
    public const string StaleCall = "The call was changed or cancelled since it was read.";
    public const string StartNotBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period may be at most 31 days.";
    public const string SameCallTwice = "A call may appear only once.";
    public const string UnstorableText = "The text may not contain a null character.";
}
