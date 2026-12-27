import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

interface BoardSearch {
  from?: string;
  call?: string;
}

function readSearch({ from, call }: Record<string, unknown>): BoardSearch {
  return {
    ...(typeof from === 'string' && !Number.isNaN(Date.parse(from)) ? { from } : {}),
    ...(typeof call === 'string' && call !== '' ? { call } : {}),
  };
}

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  validateSearch: readSearch,
  component: BoardPage,
});

export const router = createRouter({ routeTree: rootRoute.addChildren([boardRoute]) });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
