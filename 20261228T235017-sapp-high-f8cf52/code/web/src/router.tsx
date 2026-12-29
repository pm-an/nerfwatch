import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

const rootRoute = createRootRoute();

interface BoardSearch {
  /** The start of the visible period. */
  from?: string;
  /** The chosen call. */
  call?: string;
}

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: BoardPage,
  validateSearch: (search: Record<string, unknown>): BoardSearch => ({
    ...(typeof search['from'] === 'string' ? { from: search['from'] } : {}),
    ...(typeof search['call'] === 'string' ? { call: search['call'] } : {}),
  }),
});

export const router = createRouter({ routeTree: rootRoute.addChildren([boardRoute]) });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
