namespace SlackWater.Application.Common;

public static class ErrorMessages
{
    public const string InvalidInput = "The request is not valid.";
    public const string UnknownCall = "There is no call with this id.";
    public const string StaleCall = "The call was changed or cancelled in the meantime.";
    public const string BrokenRules = "The plan breaks harbour rules.";
    public const string UnknownBerth = "There is no berth with this code.";
    public const string RepeatedCall = "A call may appear only once.";
    public const string EmptyStay = "A stay must not be empty.";
    public const string UnstorableText = "The text contains a null character.";
    public const string PeriodTooLong = "The period may be at most 31 days.";
    public const string StartBeforeEnd = "The start must be before the end.";
}
