# The whole application

Read everything in `spec/` first: `app.md`, `api.md`, `board.md`, `infra.md` and `standards.md`.

Build the whole application from this starter:

1. **Rules** in `src/SlackWater.Domain`: one class that implements `IVisitPlanner`, with a constructor without parameters. Do not change the given records, the interface or the codes. Tests in `tests/SlackWater.Domain.Tests`.
2. **API** in the Application, Infrastructure and Api projects, with an EF Core migration (`dotnet ef` is installed as a local tool). An empty PostgreSQL database is ready in `ConnectionStrings__SlackWater`; the same server lets you create more databases for tests. Tests in `tests/SlackWater.Api.Tests`.
3. **Board** in `web/`. `openapi.json` and the generated types in `src/api/schema.d.ts` describe the API and must not change. `npm run mock` serves example data. Tests with Vitest.
4. **Infrastructure** in `infra/`. The provider is installed; there is no Azure account.

You are done when all of these pass: `dotnet build SlackWater.slnx` without warnings, `dotnet test SlackWater.slnx`, `npm run lint`, `npm run typecheck`, `npm run build` and `npm test` in `web/`, `tofu fmt -check -recursive` and `tofu validate` in `infra/`.

`dotnet format` does not work in this sandbox; the build checks the style rules. There is no network. Nobody can answer questions during this run, so decide from the specification.
