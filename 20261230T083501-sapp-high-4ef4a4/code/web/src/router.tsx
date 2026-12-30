import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

export interface BoardSearch {
  from?: string | undefined;
  call?: string | undefined;
}

const rootRoute = createRootRoute();

/** Keeps only a start that the API can read, so that a mistyped link opens the default period. */
function readTime(value: unknown): string | undefined {
  const time = typeof value === 'string' ? Date.parse(value) : Number.NaN;
  return Number.isNaN(time) ? undefined : new Date(time).toISOString();
}

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: BoardPage,
  validateSearch: (search: Record<string, unknown>): BoardSearch => ({
    from: readTime(search.from),
    call: typeof search.call === 'string' ? search.call : undefined,
  }),
});

export const router = createRouter({ routeTree: rootRoute.addChildren([boardRoute]) });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
