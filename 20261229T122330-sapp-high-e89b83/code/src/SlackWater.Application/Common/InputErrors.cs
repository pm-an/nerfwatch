namespace SlackWater.Application.Common;

internal static class InputErrors
{
    public const string NoNulCharacter = "The text contains a character that cannot be stored.";
    public const string UnknownBerth = "The harbour has no berth with this code.";
    public const string EndBeforeStart = "The end must be after the start.";
    public const string PeriodTooLong = "The period is too long.";
    public const string CallTwice = "A call can be planned only once in a day plan.";
}
