import { createRootRoute, createRoute, createRouter, parseSearchWith, stringifySearchWith } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';
import { readBoardSearch } from './board/boardSearch';

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: BoardPage,
  validateSearch: readBoardSearch,
});

export function createBoardRouter() {
  return createRouter({
    routeTree: rootRoute.addChildren([boardRoute]),
    // Ids and times are plain text in the address, not JSON.
    parseSearch: parseSearchWith((text) => text),
    stringifySearch: stringifySearchWith(JSON.stringify),
  });
}

export const router = createBoardRouter();

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
