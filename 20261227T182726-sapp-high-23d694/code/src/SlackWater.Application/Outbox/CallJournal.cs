using SlackWater.Application.Abstractions;
using SlackWater.Domain;

namespace SlackWater.Application.Outbox;

internal static class CallJournal
{
    /// <summary>Adds the event and its outbox message to the changes that are saved next.</summary>
    public static void Record(this IHarbourDb db, CallEvent change)
    {
        db.CallEvents.Add(change);
        db.OutboxMessages.Add(new OutboxMessage(change));
    }
}
