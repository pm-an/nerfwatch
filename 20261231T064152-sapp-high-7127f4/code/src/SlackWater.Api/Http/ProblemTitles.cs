namespace SlackWater.Api.Http;

internal static class ProblemTitles
{
    public const string InvalidInput = "The request is not valid.";
    public const string UnknownCall = "There is no call with this id.";
    public const string StaleRevision = "Someone else changed the call.";
    public const string CancelledCall = "The call is cancelled.";
    public const string BrokenRules = "The plan breaks the rules of the harbour.";
    public const string DatabaseDown = "The database does not answer.";
}
