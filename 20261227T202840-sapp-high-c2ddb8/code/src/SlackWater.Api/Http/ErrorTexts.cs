namespace SlackWater.Api.Http;

internal static class ErrorTexts
{
    public const string UnknownCall = "There is no call with this id.";
    public const string StaleRevision = "The call changed after this revision.";
    public const string CallIsCancelled = "The call is cancelled.";
    public const string BrokenRules = "The plan breaks one or more harbour rules.";
    public const string DatabaseUnreachable = "The database does not answer.";
    public const string NotATime = "The value is not an ISO 8601 time.";
    public const string NoConnectionString = "The connection string SlackWater is missing.";
}
