import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

const rootRoute = createRootRoute();

interface BoardSearch {
  from?: string;
  call?: string;
}

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  validateSearch: ({ from, call }: Record<string, unknown>): BoardSearch => ({
    ...(typeof from === 'string' ? { from } : {}),
    ...(typeof call === 'string' ? { call } : {}),
  }),
  component: BoardPage,
});

export const router = createRouter({ routeTree: rootRoute.addChildren([boardRoute]) });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
