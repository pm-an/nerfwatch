import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

const rootRoute = createRootRoute();

interface BoardSearch {
  from?: string;
  call?: string;
}

function text(value: unknown): string | undefined {
  return typeof value === 'string' ? value : undefined;
}

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  validateSearch: (search: Record<string, unknown>): BoardSearch => {
    const from = text(search.from);
    const call = text(search.call);
    return { ...(from === undefined ? {} : { from }), ...(call === undefined ? {} : { call }) };
  },
  component: BoardPage,
});

export const router = createRouter({ routeTree: rootRoute.addChildren([boardRoute]) });

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
