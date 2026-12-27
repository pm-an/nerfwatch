namespace SlackWater.Api.Http;

internal static class Routes
{
    public const string Board = "/api/board";
    public const string Calls = "/api/calls";
    public const string CallSuggestion = "{id:guid}/suggestion";
    public const string CallPlan = "{id:guid}/plan";
    public const string CallCancel = "{id:guid}/cancel";
    public const string CallHistory = "{id:guid}/history";
    public const string Closures = "/api/closures";
    public const string DayPlan = "/api/day-plan";
    public const string Health = "/health";
}
