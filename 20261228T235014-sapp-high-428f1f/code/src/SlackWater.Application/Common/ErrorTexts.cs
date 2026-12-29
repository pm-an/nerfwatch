namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string UnknownCall = "There is no call with this id.";
    public const string StaleCall = "The call was changed or cancelled in the meantime.";
    public const string UnknownBerth = "The harbour has no berth with this code.";
    public const string NullCharacter = "The text must not contain a null character.";
    public const string StartBeforeEnd = "The start must be before the end.";
    public const string PeriodTooLong = "The period must not be longer than 31 days.";
    public const string RepeatedCall = "A call may appear only once.";
}
