namespace SlackWater.Application.Common;

internal static class ErrorTexts
{
    public const string CallNotFound = "There is no call with this id.";
    public const string CallChanged = "The call was changed or cancelled since this revision.";
    public const string VesselNameLength = "The vessel name must have 1 to 100 characters.";
    public const string ReasonLength = "The reason must have 1 to 200 characters.";
    public const string NullCharacter = "The text must not contain a null character.";
    public const string StartBeforeEnd = "The start must be before the end.";
    public const string PeriodRequired = "The period needs a start and an end.";
    public const string PeriodTooLong = "The period must be at most 31 days.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string NoStays = "The plan needs at least one stay.";
    public const string EmptyStay = "A stay must not be null.";
    public const string RepeatedCall = "Each call may appear only once.";
}
