import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

/** What is worth sharing about the board: the start of the period and the chosen call. */
export interface BoardSearch {
  from?: string;
  call?: string;
}

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: BoardPage,
  validateSearch: ({ from, call }: Record<string, unknown>): BoardSearch => ({
    ...(typeof from === 'string' ? { from } : {}),
    ...(typeof call === 'string' ? { call } : {}),
  }),
});

export const routeTree = rootRoute.addChildren([boardRoute]);

export const router = createRouter({ routeTree });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
