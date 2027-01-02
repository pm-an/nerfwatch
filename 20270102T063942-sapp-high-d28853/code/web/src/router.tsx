import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

/** What the planner looks at, kept in the URL so that it can be shared. */
interface BoardSearch {
  from?: string;
  call?: string;
}

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  validateSearch: (search: Record<string, unknown>): BoardSearch => ({
    ...(typeof search.from === 'string' && !Number.isNaN(Date.parse(search.from)) ? { from: search.from } : {}),
    ...(typeof search.call === 'string' ? { call: search.call } : {}),
  }),
  component: BoardPage,
});

export const router = createRouter({ routeTree: rootRoute.addChildren([boardRoute]) });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
