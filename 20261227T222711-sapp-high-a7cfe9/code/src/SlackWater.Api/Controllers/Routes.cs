namespace SlackWater.Api.Controllers;

internal static class Routes
{
    public const string Calls = "api/calls";
    public const string Suggestion = "{id:guid}/suggestion";
    public const string Plan = "{id:guid}/plan";
    public const string Cancel = "{id:guid}/cancel";
    public const string History = "{id:guid}/history";
    public const string Board = "api/board";
    public const string Closures = "api/closures";
    public const string DayPlan = "api/day-plan";
    public const string Health = "health";
}
