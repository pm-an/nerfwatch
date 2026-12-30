namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string BerthUnknown = "The harbour has no such berth.";
    public const string CallChanged = "The call was changed or cancelled by someone else.";
    public const string CallUnknown = "There is no such call.";
    public const string CallTwice = "A call appears more than once.";
    public const string DatabaseSilent = "The database does not answer.";
    public const string NoZeroCharacter = "The text contains a character that cannot be stored.";
    public const string PeriodTooLong = "The period is longer than 31 days.";
    public const string StartNotBeforeEnd = "The start is not before the end.";
    public const string StaysMissing = "The plan has no stays.";
}
