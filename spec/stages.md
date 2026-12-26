# Stages

Every stage starts from the same fixed starting point, so a weak result in one stage cannot spoil the next. The model gets `app.md`, `standards.md` and the stage text below, and nothing else.

| Stage | Starting point | Task |
|---|---|---|
| 1. Rules | Starter solution with empty Domain | Tide height, all rule checks and the suggestion, as pure code, with tests |
| 2. API | Reference Domain | Persistence, migration, seven endpoints, history, outbox and concurrency, with tests |
| 3. Board | Reference OpenAPI file and a mock server | The whole board screen, with tests |
| 4. Infra | Reference application | Container builds, a compose file for local use, OpenTofu for Azure and a CI workflow |

These stages, and a run that builds the whole application from the empty starter, are not part of the daily result. The daily run is the [day plan](day-plan.md).

The starter holds what would only burn tokens: solution and project files, locked packages, lint and analyzer settings, design tokens, and a small set of shared components.
