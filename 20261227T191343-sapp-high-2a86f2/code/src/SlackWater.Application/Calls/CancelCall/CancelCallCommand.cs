namespace SlackWater.Application.Calls.CancelCall;

public sealed record CancelCallCommand(Guid CallId, int ExpectedRevision);
