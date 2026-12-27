# Slack Water: application specification

Frozen once a baseline starts. Any later change starts a new series.

Slack Water plans ships into a small tidal harbour. The channel is shallow, so a loaded ship can only come in or leave around high water. The harbour planner needs one board that shows the tide, the berths and the ships, and that never accepts a plan the water does not allow.

## 1. Data

All times are UTC. All depths, heights and lengths are metres. Money, sign-in and user accounts are out of scope.

- **Berth**: code, length, depth at chart datum, shore power yes/no.
- **Ship call**: vessel name, length, draught, needs shore power, requested arrival, stay in minutes, priority from 1 to 5, status, planned berth, planned arrival, revision.
- **Tide point**: time and height of one high or low water.
- **Closure**: from, to, reason.
- **Harbour rules**: valid from, channel depth at chart datum, under-keel clearance, berth clearance, turnaround minutes, transit minutes.
- **Call event**: call, time, what happened, details. Append-only.

Call status: `Waiting`, `Planned`, `NeedsReplan`, `Cancelled`.

### Seed

| Berth | Length | Depth | Shore power |
|---|---|---|---|
| A | 120 | 6.5 | yes |
| B | 90 | 5.0 | no |
| C | 180 | 9.0 | yes |

Rules valid from 2027-01-01: channel 5.0, under-keel clearance 1.0, berth clearance 0.3, turnaround 30, transit 60.

| Tide point | Height | Tide point | Height |
|---|---|---|---|
| 2027-03-01 00:20 | 0.6 | 2027-03-02 13:30 | 0.9 |
| 2027-03-01 06:30 | 4.4 | 2027-03-02 19:40 | 4.1 |
| 2027-03-01 12:45 | 0.8 | 2027-03-03 01:50 | 0.8 |
| 2027-03-01 18:55 | 4.2 | 2027-03-03 08:00 | 4.2 |
| 2027-03-02 01:05 | 0.7 | 2027-03-03 14:15 | 1.0 |
| 2027-03-02 07:15 | 4.3 | 2027-03-03 20:25 | 4.0 |
| | | 2027-03-04 02:35 | 0.9 |

## 2. Rules

**Tide height** between two neighbouring points `(t1, h1)` and `(t2, h2)`:

`h(t) = (h1 + h2) / 2 + (h1 - h2) / 2 * cos(pi * (t - t1) / (t2 - t1))`

Check: 4.400 at 2027-03-01 06:30, 3.912 at 08:00, 2.562 at 09:40.

A ship enters during the transit time before arrival and leaves during the transit time after the stay ends. A plan is valid when every rule holds:

| Code | Rule |
|---|---|
| `tide.unknown` | Tide points cover the whole visit, both transits included. |
| `berth.length` | Berth length is at least 1.1 times the vessel length. |
| `berth.power` | A vessel that needs shore power gets a berth that has it. |
| `channel.depth` | Channel depth plus tide is at least draught plus under-keel clearance throughout both transits. |
| `berth.depth` | Berth depth plus tide is at least draught plus berth clearance throughout the stay. |
| `berth.occupied` | At least the turnaround time separates two planned stays at one berth. |
| `channel.busy` | The channel takes one transit at a time. A transit may start the moment another ends. |
| `harbour.closed` | Neither transit overlaps a closure. |

The rules in force are the ones valid at the planned arrival; there is always at least one version. Another ship's transits use the rules valid at its own arrival. Tide heights are rounded to millimetres before they are compared. A ship is never in conflict with its own earlier plan. Transits, stays and closures include their start and exclude their end. All broken rules are reported, not only the first. If the tide is unknown, depth rules are not evaluated.

**Suggestion.** From the requested arrival, try every 5 minutes for 48 hours, both ends included. The first arrival with a valid berth wins. If several berths fit, take the shortest, then the lowest code. If none fits, say so.

Worked examples on the seed with no other calls, vessel length 80, draught 6.4, no shore power:

| Requested | Stay | Suggestion |
|---|---|---|
| 2027-03-01 10:00 | 3 h | 16:45 the same day, berth B |
| 2027-03-01 10:00 | 5 h | None: too long for one high water, too short to reach the next |
| 2027-03-01 08:00 | 9 h | 08:00, berth A |

**Day plan.** All calls that wait or need a new plan can be planned together, so that the harbour as a whole waits as little as possible. What such a plan may do, what it costs and how long it may take is in `day-plan.md`. A proposal changes nothing. The planner accepts it as a whole: either every stay is saved or none.

**Closure.** Adding a closure moves every planned call whose transit it overlaps to `NeedsReplan`. The call keeps its planned berth and time for reference but no longer blocks others.

**History.** Every create, plan, replan, closure effect and cancellation writes one call event in the same transaction as the change.

## 3. API

The exact requests and shapes are in `api.md`.

Errors use problem details: 400 for invalid input, 404 for unknown ids, 409 for an old revision, 422 with `violations` (the rule codes) for a plan that breaks rules. Planning a cancelled call is a 409. Two requests that compete for the same berth or channel time never both succeed.

## 4. Board

One screen, for a planner who keeps it open all day.

- Time runs left to right, 48 hours, with berths as rows and planned stays as bars. Transits are visible at both ends of a bar.
- The tide runs through the same time axis, so the link between water and plan is visible without reading numbers.
- Waiting calls and calls to replan are listed beside the board.
- Choosing a call shows when the water lets that ship move, and the suggested slot as a preview. The planner can accept it, or pick another berth and time.
- The planner can ask for a plan of the whole day, see it as a preview, and accept or discard it.
- A rejected plan names every broken rule in plain words and keeps what the planner entered.
- If someone else changed the call, the planner is told, sees the new state and can try again.
- Loading, empty and failed states are designed, not left blank.
- Everything works by keyboard and from 360 to 1920 pixels wide.

## 5. Look

A nautical chart, not an admin dashboard. Paper, ink and water; depth shown by tone. Colour carries meaning: water, a ship, a problem. The design tokens in `web/src/styles.css` are fixed; CSS of your own goes in other files. Composition, hierarchy, the drawing of tide and ships, and motion are open. Motion is short and respects reduced-motion settings.
