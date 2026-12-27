namespace SlackWater.Application.Board;

public sealed record GetBoardQuery(DateTimeOffset? From, DateTimeOffset? To);
