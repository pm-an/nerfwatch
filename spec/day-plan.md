# Slack Water: the day plan

The planner places one ship at a time. The day plan places all waiting ships together, so that the harbour as a whole waits as little as possible.

`IDayPlanner.Plan(state, calls)` returns the stays to add. `state` is as in `app.md`; its `PlannedStays` are fixed and stay where they are.

**What a plan may do**

- Each call appears at most once, with its own stay length.
- The arrival is the requested arrival plus a whole number of 5-minute steps, from 0 up to and including 48 hours.
- Every rule in `app.md` section 2 holds for every added stay, with all fixed and all other added stays in place.
- A call may be left out.

**What a plan costs**

A planned call costs its priority times the minutes between requested and planned arrival. A call that is left out costs its priority times 4,320. The plan costs the sum. Lower is better.

**Limits**

- The same input gives the same plan. The planner does not read a clock, does not start threads and uses only the .NET base library.
- One harbour takes at most 10 seconds of processor time in a Debug build on one core. A plan that takes longer counts as no plan.

**How it is judged**

On harbours you do not see, with 3 to 6 berths, 18 to 40 calls, priorities 1 to 5, stays of 2 to 12 hours, requested arrivals spread over about two days, some fixed stays, some closures and sometimes a second version of the rules that starts during the period. The tide points cover all of it.

For each harbour the cost is placed between two others: placing calls one by one in order of requested arrival, each at its suggested slot, scores 0; the best plan known scores 1. An invalid plan scores 0. The result is the mean.
