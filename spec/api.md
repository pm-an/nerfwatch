# API contract

JSON in camelCase. Times are ISO 8601. A request may use any offset; answers are in UTC with `Z`. Depths and lengths are numbers in metres.

- **Call**: `id`, `vesselName`, `length`, `draught`, `needsShorePower`, `requestedArrival`, `stayMinutes`, `priority`, `status`, `plannedBerth` or null, `plannedArrival` or null, `revision` (whole number, starts at 1, grows with every change).
- **Berth**: `code`, `length`, `depth`, `hasShorePower`.
- **Closure**: `id`, `from`, `to`, `reason`.
- **Tide point**: `at`, `height`.
- **Rules**: `validFrom`, `channelDepth`, `underKeelClearance`, `berthClearance`, `turnaroundMinutes`, `transitMinutes`.
- **Event**: `at`, `kind` (`Created`, `Planned`, `Replanned`, `ClosureAffected`, `Cancelled`), `details` (text).

| Request | Body | Answer |
|---|---|---|
| `GET /api/board?from=&to=` | | `berths`, `calls`, `closures`, `tides`, `rules` |
| `POST /api/calls` | `vesselName`, `length`, `draught`, `needsShorePower`, `requestedArrival`, `stayMinutes`, optional `priority` | 201, call |
| `GET /api/calls/{id}/suggestion` | | `slot`: null or `berth`, `arrival` |
| `PUT /api/calls/{id}/plan` | `berth`, `arrival`, `expectedRevision` | call |
| `POST /api/calls/{id}/cancel` | `expectedRevision` | call |
| `POST /api/closures` | `from`, `to`, `reason` | 201, `closure`, `affectedCalls` |
| `GET /api/day-plan` | | `stays`, `leftOut`, `cost` |
| `PUT /api/day-plan` | `stays` | `calls` |
| `GET /api/calls/{id}/history` | | list of events, newest first |
| `GET /health` | | 200 when the database answers |

**Board.** Every `Waiting` and `NeedsReplan` call, and every `Planned` call whose visit with both transits overlaps the period. No cancelled calls. Closures that overlap the period. Tide points in the period plus the nearest one on each side. All rule versions.

**Day plan.** `GET` proposes a plan for every `Waiting` and `NeedsReplan` call around the stays already planned, and saves nothing. A stay has `callId`, `berth`, `arrival` and `expectedRevision`; `leftOut` lists the ids of calls without a place; `cost` is the cost from `day-plan.md`. `PUT` takes stays of the same shape, for any calls that are not cancelled, and saves all of them or none. The rules are checked on the harbour as it will be with all sent stays in place, so two planned calls may swap places in one request. Saving checks the rules of `app.md` section 2 only, not the 5-minute steps or the 48 hours. `calls` has the saved calls in the order they were sent. Each saved call gets its own event and outbox message.

**Input.** Priority a whole number from 1 to 5, by default 1. Vessel name 1 to 100 characters, length and draught above 0, stay 30 to 20160 minutes, closure and period start before their end, period at most 31 days, reason 1 to 200 characters. An unknown berth code in a plan is a 400, and so is a day plan without stays or with the same call twice.

**Order of checks for a plan and for a day plan.** 400, 404, 409, 422. The 422 of a day plan lists every broken rule of all its stays, each code once. Cancelling a cancelled call is a 409. A failed request changes nothing.

**Errors.** Every answer above 399 is a problem document (`application/problem+json`), also for an unknown address, a wrong method or a body that is not JSON. No request, however unusual, gets a server error, and no accepted call or closure stops the board, a suggestion or the day plan from serving the others.

**Storage.** PostgreSQL through `ConnectionStrings__SlackWater`. The API applies its migrations and adds the seed when it starts on an empty database. Events are rows in `call_events`, outbox messages rows in `outbox_messages`, one of each for every change to a call.
