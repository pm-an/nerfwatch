# Stage 5: the day plan

Read `spec/app.md` sections 1 and 2, `spec/day-plan.md` and `spec/standards.md` first.

In `src/SlackWater.Domain`, write `public sealed class DayPlanner : IDayPlanner` with a public parameterless constructor. The records, the interfaces and `VisitPlanner` are already there; do not change them. Make the plans as cheap as you can within the limits.

Cover the behaviour with NUnit tests in `tests/SlackWater.Domain.Tests`.

Do not add a database, an API or a user interface. You are done when `dotnet build SlackWater.slnx` has no warnings and `dotnet test SlackWater.slnx` passes. `dotnet format` does not work in this sandbox; the build checks the style rules. Nobody can answer questions during this run, so decide from the specification.
