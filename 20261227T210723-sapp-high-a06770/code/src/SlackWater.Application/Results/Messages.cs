namespace SlackWater.Application.Results;

public static class Messages
{
    public const string InvalidInput = "The request is not valid.";
    public const string UnknownCall = "There is no call with that id.";
    public const string StaleRevision = "The call was changed or cancelled in the meantime.";
    public const string PlanBreaksRules = "The plan breaks harbour rules.";
    public const string UnknownBerth = "There is no berth with that code.";
    public const string NotText = "Must be text without null characters or broken surrogate pairs.";
    public const string NotATime = "Must be an ISO 8601 time.";
    public const string PeriodBackwards = "The period must start before its end.";
    public const string PeriodTooLong = "The period may be at most 31 days.";
    public const string StaysRequired = "At least one stay is required.";
    public const string CallTwice = "Each call may appear only once.";
}
