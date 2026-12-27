namespace SlackWater.Api.Http;

internal static class ApiRoutes
{
    public const string Board = "/api/board";
    public const string Calls = "/api/calls";
    public const string Suggestion = "{id}/suggestion";
    public const string Plan = "{id}/plan";
    public const string Cancel = "{id}/cancel";
    public const string History = "{id}/history";
    public const string Closures = "/api/closures";
    public const string DayPlan = "/api/day-plan";
    public const string Health = "/health";
}
