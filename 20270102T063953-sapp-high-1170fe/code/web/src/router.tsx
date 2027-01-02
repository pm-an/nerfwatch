import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';
import { parseSearch, readSearch, stringifySearch } from './search';

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  validateSearch: readSearch,
  component: BoardPage,
});

export const createBoardRouter = () => createRouter({ routeTree: rootRoute.addChildren([boardRoute]), parseSearch, stringifySearch });

export const router = createBoardRouter();

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
