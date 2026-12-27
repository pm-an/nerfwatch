namespace SlackWater.Application.Calls.SuggestSlot;

public sealed record SlotResponse(string Berth, DateTimeOffset Arrival);

public sealed record SuggestionResponse(SlotResponse? Slot);
