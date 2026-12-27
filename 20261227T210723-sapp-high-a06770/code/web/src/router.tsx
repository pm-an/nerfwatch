import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

const rootRoute = createRootRoute();

interface BoardSearch {
  from?: string;
  call?: string;
}

/** Keeps what the board understands; a start that is no time is as good as none. */
function boardSearch(search: Record<string, unknown>): BoardSearch {
  const { from, call } = search;
  return {
    ...(typeof from === 'string' && !Number.isNaN(Date.parse(from)) ? { from } : {}),
    ...(typeof call === 'string' ? { call } : {}),
  };
}

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  validateSearch: boardSearch,
  component: BoardPage,
});

export const router = createRouter({ routeTree: rootRoute.addChildren([boardRoute]) });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
