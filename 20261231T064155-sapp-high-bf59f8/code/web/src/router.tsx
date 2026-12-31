import { createRootRoute, createRoute, createRouter, type RouterHistory } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

interface BoardSearch {
  from?: string;
  call?: string;
}

/** Keeps what the URL says only when it can be used. */
function boardSearch(search: Record<string, unknown>): BoardSearch {
  const { from, call } = search;
  return {
    ...(typeof from === 'string' && !Number.isNaN(Date.parse(from)) ? { from } : {}),
    ...(typeof call === 'string' ? { call } : {}),
  };
}

export function createAppRouter(history?: RouterHistory) {
  const rootRoute = createRootRoute();
  const boardRoute = createRoute({
    getParentRoute: () => rootRoute,
    path: '/',
    component: BoardPage,
    validateSearch: boardSearch,
  });
  return createRouter({ routeTree: rootRoute.addChildren([boardRoute]), ...(history ? { history } : {}) });
}

export const router = createAppRouter();

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
