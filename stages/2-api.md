# Stage 2: API

Read `spec/app.md` (sections 1 to 3), `spec/api.md` and `spec/standards.md` first.

The rules in `src/SlackWater.Domain` are finished: use `VisitPlanner`, and do not change it, the records or the interface. The Application, Infrastructure and Api projects are empty shells with their packages. Build the API in them, with an EF Core migration (`dotnet ef` is installed as a local tool).

An empty PostgreSQL database is ready in `ConnectionStrings__SlackWater`. The same server lets you create more databases for tests.

Cover the behaviour with NUnit tests in `tests/SlackWater.Api.Tests`. Do not build a user interface. You are done when `dotnet build SlackWater.slnx` has no warnings and `dotnet test SlackWater.slnx` passes. `dotnet format` does not work in this sandbox; the build checks the style rules. Nobody can answer questions during this run, so decide from the specification.
