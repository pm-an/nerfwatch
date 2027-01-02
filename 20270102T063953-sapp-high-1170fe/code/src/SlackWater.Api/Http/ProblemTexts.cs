namespace SlackWater.Api.Http;

internal static class ProblemTexts
{
    public const string UnknownCall = "There is no call with this id.";
    public const string CallChanged = "The call was changed or cancelled in the meantime.";
    public const string RulesBroken = "The plan breaks rules of the harbour.";
    public const string DatabaseDown = "The database does not answer.";
    public const string NotATime = "Use an ISO 8601 time, such as 2027-03-01T16:45:00Z.";
    public const string Violations = "violations";
}
