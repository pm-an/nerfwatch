import { createRootRoute, createRoute, createRouter, type RouterHistory } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

interface BoardSearch {
  from?: string;
  call?: string;
}

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: BoardPage,
  validateSearch: (search: Record<string, unknown>): BoardSearch => ({
    ...(typeof search.from === 'string' ? { from: search.from } : {}),
    ...(typeof search.call === 'string' ? { call: search.call } : {}),
  }),
});

/** Both parts of the address are plain text, so they are kept as they are and not read as JSON. */
export function createBoardRouter(history?: RouterHistory) {
  return createRouter({
    routeTree: rootRoute.addChildren([boardRoute]),
    parseSearch: (search) => Object.fromEntries(new URLSearchParams(search)),
    stringifySearch: (search) => {
      const text = new URLSearchParams(search as Record<string, string>).toString();
      return text === '' ? '' : `?${text}`;
    },
    ...(history ? { history } : {}),
  });
}

export const router = createBoardRouter();

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
