# API contract

JSON in camelCase. Times are ISO 8601 in UTC with `Z`. Depths and lengths are numbers in metres.

- **Call**: `id`, `vesselName`, `length`, `draught`, `needsShorePower`, `requestedArrival`, `stayMinutes`, `status`, `plannedBerth` or null, `plannedArrival` or null, `revision` (whole number, starts at 1, grows with every change).
- **Berth**: `code`, `length`, `depth`, `hasShorePower`.
- **Closure**: `id`, `from`, `to`, `reason`.
- **Tide point**: `at`, `height`.
- **Rules**: `validFrom`, `channelDepth`, `underKeelClearance`, `berthClearance`, `turnaroundMinutes`, `transitMinutes`.
- **Event**: `at`, `kind` (`Created`, `Planned`, `Replanned`, `ClosureAffected`, `Cancelled`), `details` (text).

| Request | Body | Answer |
|---|---|---|
| `GET /api/board?from=&to=` | | `berths`, `calls`, `closures`, `tides`, `rules` |
| `POST /api/calls` | `vesselName`, `length`, `draught`, `needsShorePower`, `requestedArrival`, `stayMinutes` | 201, call |
| `GET /api/calls/{id}/suggestion` | | `slot`: null or `berth`, `arrival` |
| `PUT /api/calls/{id}/plan` | `berth`, `arrival`, `expectedRevision` | call |
| `POST /api/calls/{id}/cancel` | `expectedRevision` | call |
| `POST /api/closures` | `from`, `to`, `reason` | 201, `closure`, `affectedCalls` |
| `GET /api/calls/{id}/history` | | list of events, newest first |
| `GET /health` | | 200 when the database answers |

**Board.** Every `Waiting` and `NeedsReplan` call, and every `Planned` call whose visit with both transits overlaps the period. No cancelled calls. Closures that overlap the period. Tide points in the period plus the nearest one on each side. All rule versions.

**Input.** Vessel name 1 to 100 characters, length and draught above 0, stay 30 to 20160 minutes, closure and period start before their end, period at most 31 days, reason 1 to 200 characters. An unknown berth code in a plan is a 400.

**Order of checks for a plan.** 400, 404, 409, 422. Cancelling a cancelled call is a 409. A failed request changes nothing.

**Storage.** PostgreSQL through `ConnectionStrings__SlackWater`. The API applies its migrations and adds the seed when it starts on an empty database. Events are rows in `call_events`, outbox messages rows in `outbox_messages`, one of each for every change to a call.
