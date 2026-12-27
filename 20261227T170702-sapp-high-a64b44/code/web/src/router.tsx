import { createRootRoute, createRoute, createRouter, type RouterHistory } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

interface BoardSearch {
  /** The start of the visible period. */
  from?: string;
  /** The id of the chosen call. */
  call?: string;
}

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: BoardPage,
  validateSearch: ({ from, call }: Record<string, unknown>): BoardSearch => ({
    ...(typeof from === 'string' && !Number.isNaN(Date.parse(from)) ? { from } : {}),
    ...(typeof call === 'string' && call !== '' ? { call } : {}),
  }),
});

const routeTree = rootRoute.addChildren([boardRoute]);

export const createBoardRouter = (history?: RouterHistory) => createRouter({ routeTree, ...(history ? { history } : {}) });

export const router = createBoardRouter();

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
