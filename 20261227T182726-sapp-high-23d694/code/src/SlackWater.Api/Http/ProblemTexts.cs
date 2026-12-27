namespace SlackWater.Api.Http;

internal static class ProblemTexts
{
    public const string UnknownCall = "There is no call with this id.";
    public const string Conflict = "The call was changed or cancelled in the meantime.";
    public const string RulesBroken = "The plan breaks rules of the harbour.";
    public const string Unavailable = "The database does not answer.";
    public const string NotATime = "The value is not an ISO 8601 time.";
}
