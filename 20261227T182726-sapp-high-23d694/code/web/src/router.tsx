import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';
import { readBoardSearch } from './board/boardSearch';

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  validateSearch: readBoardSearch,
  component: BoardPage,
});

export const router = createRouter({ routeTree: rootRoute.addChildren([boardRoute]) });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
