using SlackWater.Domain;

namespace SlackWater.Application.Harbour;

/// <summary>A place that the planner chose for a call, after seeing one revision of it.</summary>
internal sealed record RequestedStay(Guid CallId, Slot Slot, int ExpectedRevision);
