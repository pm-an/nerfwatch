import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';
import { parseIso, toIso } from './shared/time';

export interface BoardSearch {
  from?: string;
  call?: string;
}

function readBoardSearch(search: Record<string, unknown>): BoardSearch {
  const from = typeof search.from === 'string' ? parseIso(search.from) : undefined;
  return {
    ...(from ? { from: toIso(from) } : {}),
    ...(typeof search.call === 'string' ? { call: search.call } : {}),
  };
}

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  validateSearch: readBoardSearch,
  component: BoardPage,
});

export const routeTree = rootRoute.addChildren([boardRoute]);

export const router = createRouter({ routeTree });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
