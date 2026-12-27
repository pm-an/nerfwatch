import { createRootRoute, createRoute, createRouter, type RouterHistory } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

/** What the URL carries: the start of the period in view and the chosen call. */
export interface BoardSearch {
  from?: string;
  call?: string;
}

const rootRoute = createRootRoute();

const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: BoardPage,
  validateSearch: (search: Record<string, unknown>): BoardSearch => ({
    ...(typeof search.from === 'string' ? { from: search.from } : {}),
    ...(typeof search.call === 'string' ? { call: search.call } : {}),
  }),
});

const routeTree = rootRoute.addChildren([boardRoute]);

export const createAppRouter = (history?: RouterHistory) =>
  createRouter({ routeTree, ...(history ? { history } : {}) });

export const router = createAppRouter();

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
