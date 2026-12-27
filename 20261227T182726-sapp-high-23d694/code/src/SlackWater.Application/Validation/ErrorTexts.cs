namespace SlackWater.Application.Validation;

internal static class ErrorTexts
{
    public const string TooLong = "The text is too long.";
    public const string UnreadableCharacter = "The text has a character that cannot be saved.";
    public const string NotAboveZero = "The value must be above 0.";
    public const string UnknownBerth = "The harbour has no berth with this code.";
    public const string EndNotAfterStart = "The start must be before the end.";
    public const string PeriodTooLong = "The period is longer than 31 days.";
    public const string NoStays = "The day plan has no stays.";
    public const string EmptyStay = "A stay cannot be null.";
    public const string RepeatedCall = "A call has more than one stay.";
}
