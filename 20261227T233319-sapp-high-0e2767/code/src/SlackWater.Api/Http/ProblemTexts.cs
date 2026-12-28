namespace SlackWater.Api.Http;

internal static class ProblemTexts
{
    public const string UnknownCall = "There is no call with this id.";
    public const string OutdatedCall = "The call has changed or is cancelled.";
    public const string BrokenRules = "The plan breaks the rules of the harbour.";
    public const string DatabaseDown = "The database does not answer.";
    public const string Violations = "violations";
}
