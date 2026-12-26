# Stage 1: rules

Read `spec/app.md` and `spec/standards.md` first. Only sections 1 and 2 of the application matter in this stage.

In `src/SlackWater.Domain`, write `public sealed class VisitPlanner : IVisitPlanner` with a public parameterless constructor. The records, the interface and the violation codes are already there; do not change them. An unknown berth code is an `ArgumentException`.

Cover the behaviour with NUnit tests in `tests/SlackWater.Domain.Tests`.

Do not add a database, an API or a user interface. You are done when `dotnet build SlackWater.slnx` has no warnings and `dotnet test SlackWater.slnx` passes. `dotnet format` does not work in this sandbox; the build checks the style rules. Nobody can answer questions during this run, so decide from the specification.
