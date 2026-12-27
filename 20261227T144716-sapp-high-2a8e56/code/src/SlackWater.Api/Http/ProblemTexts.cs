namespace SlackWater.Api.Http;

internal static class ProblemTexts
{
    public const string UnknownCall = "There is no such call.";
    public const string Conflict = "The call was changed or cancelled in the meantime.";
    public const string RulesBroken = "The plan breaks harbour rules.";
    public const string DatabaseUnreachable = "The database does not answer.";
}
