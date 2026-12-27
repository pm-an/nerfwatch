import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';
import { readSearch, writeSearch, type BoardSearch } from './board/search';

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  validateSearch: ({ from, call }: Record<string, unknown>): BoardSearch => ({
    ...(typeof from === 'string' ? { from } : {}),
    ...(typeof call === 'string' ? { call } : {}),
  }),
  component: BoardPage,
});

export const router = createRouter({
  routeTree: rootRoute.addChildren([boardRoute]),
  parseSearch: readSearch,
  stringifySearch: writeSearch,
});

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
