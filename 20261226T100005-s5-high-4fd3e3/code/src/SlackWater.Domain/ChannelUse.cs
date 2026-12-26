namespace SlackWater.Domain;

/// <summary>Where the transits of one slot group start in their lanes at step 0, and what they block in every lane.</summary>
internal sealed record ChannelUse(ulong[] Inbound, int InboundStart, ulong[] Outbound, int OutboundStart, BlockedRun[] Runs);

/// <summary>The starts in one lane that a transit blocks when its call arrives at step 0. Each later step moves the run by one.</summary>
internal sealed record BlockedRun(ulong[] Blocked, int First, int Length);
