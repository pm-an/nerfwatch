namespace SlackWater.Application.Common;

public static class ErrorTexts
{
    public const string InvalidRequest = "The request is not valid.";
    public const string RulesBroken = "The plan breaks the rules of the harbour.";
    public const string CallNotFound = "There is no call with this id.";
    public const string SomeCallNotFound = "There is no call for at least one of the stays.";
    public const string CallChanged = "The call was cancelled or changed since it was read.";
    public const string DatabaseSilent = "The database does not answer.";

    internal const string Required = "A value is required.";
    internal const string UnknownBerth = "There is no berth with this code.";
    internal const string EndBeforeStart = "The start must be before the end.";
    internal const string TextUnreadable = "The text contains a character that cannot be stored.";
    internal const string NoStays = "The day plan has no stays.";
    internal const string CallTwice = "A call may appear only once.";

    internal static string PeriodTooLong(int days) => $"The period may be at most {days} days.";

    internal static string TextLength(int longest) => $"The text must have 1 to {longest} characters.";
}
