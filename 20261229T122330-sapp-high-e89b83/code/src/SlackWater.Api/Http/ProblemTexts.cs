namespace SlackWater.Api.Http;

internal static class ProblemTexts
{
    public const string NoTime = "The value is not an ISO 8601 time.";
    public const string UnknownCall = "There is no call with this id.";
    public const string ChangedCall = "The call was changed or cancelled in the meantime.";
    public const string BrokenRules = "The plan breaks rules of the harbour.";
    public const string NoDatabase = "The database does not answer.";
}
