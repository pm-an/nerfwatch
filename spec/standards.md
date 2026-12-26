# Coding standards

These rules are given to the model with every stage and are what the quality scan checks.

## Stack

.NET 10, ASP.NET Core, EF Core, PostgreSQL, NUnit. React 19, TypeScript strict, Vite, TanStack Router and Query, Tailwind 4, Vitest. OpenTofu for Azure. Versions are locked in the starter; do not add or upgrade packages.

## Backend

1. Layers: Domain, Application, Infrastructure, Api. Domain depends on nothing. Business rules live in Domain, not in handlers or controllers.
2. One command or query, its validator and its handler per use case. Controllers only translate HTTP.
3. Expected failures are returned as a typed result. Exceptions are for the unexpected and are never swallowed.
4. The change, its history event and its outbox message are saved in one transaction.
5. Updates carry an expected revision. A stale one is a conflict, never a silent overwrite.
6. Internal database ids never leave the API. Public ids are GUIDs.
7. Reads project to response types without tracking. No query inside a loop. Filtering and counting happen in the database.
8. Time comes from `TimeProvider`. Every async call passes the cancellation token.
9. Rule values are data with a start date, never constants in code.
10. Error texts and routes are named constants.

## Frontend

1. A feature is a `useXBehavior` hook with all state and data, and an `XView` that only renders.
2. Server data lives in TanStack Query. Choices worth sharing, such as the selected call, live in the URL.
3. API types are generated from the OpenAPI file, never written by hand.
4. Every visible text and accessible name comes from the translation file.
5. Views use the shared components from the starter. Colours, spacing and type come from tokens.
6. No `any`, no non-null assertions, no disabled lint rules.

## Both

1. Warnings are errors. Types are complete.
2. No comments that repeat the code. Comment only a reason the code cannot show.
3. No dead code, no duplicated logic, no unused options, nothing the specification does not ask for.
4. Methods stay under 50 lines.
5. Tests check behaviour and would fail if the behaviour broke.
6. No secrets in code or configuration.
