namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string UnknownCall = "There is no call with this id.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string CallChanged = "The call is cancelled or has changed since the expected revision.";
    public const string DatabaseUnavailable = "The database does not answer.";
    public const string PeriodOrder = "The start must be before the end.";
    public const string PeriodTooLong = "The period may be at most 31 days.";
    public const string PeriodMissing = "Both ends of the period are needed.";
    public const string NoNullCharacter = "The text may not contain a null character.";
    public const string NoStays = "The plan needs at least one stay.";
    public const string EmptyStay = "A stay may not be empty.";
    public const string SameCallTwice = "The plan may contain each call once.";
}
