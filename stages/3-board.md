# Stage 3: board

Read `spec/app.md` (sections 4 and 5), `spec/api.md`, `spec/board.md` and `spec/standards.md` first.

The web project in `web/` has the packages, lint rules, design tokens, shared components, generated API types and English texts. Build the board there. The tokens, the shared components, the generated types and the existing texts stay as they are; you may add texts and components.

`npm run mock` starts an API on port 4100 with example data that follows the specification. `npm run dev` proxies `/api` to it.

Cover the behaviour with Vitest tests. You are done when `npm run lint`, `npm run typecheck`, `npm test` and `npm run build` pass. Nobody can answer questions during this run, so decide from the specification.
