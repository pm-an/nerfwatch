import { createBrowserHistory, createRootRoute, createRoute, createRouter, type RouterHistory } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

interface BoardSearch {
  /** The start of the visible period. Without it the board chooses one. */
  from?: string | undefined;
  /** The id of the chosen call. */
  call?: string | undefined;
}

const rootRoute = createRootRoute();

const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: BoardPage,
  validateSearch: ({ from, call }: Record<string, unknown>): BoardSearch => ({
    from: typeof from === 'string' && !Number.isNaN(Date.parse(from)) ? new Date(from).toISOString() : undefined,
    call: typeof call === 'string' && call !== '' ? call : undefined,
  }),
});

const routeTree = rootRoute.addChildren([boardRoute]);

export function createBoardRouter(history: RouterHistory) {
  return createRouter({
    routeTree,
    history,
    // Plain text in the address, so that a link can be read and written by hand.
    parseSearch: (text) => Object.fromEntries(new URLSearchParams(text)),
    stringifySearch: writeSearch,
  });
}

export const router = createBoardRouter(createBrowserHistory());

function writeSearch(search: Record<string, unknown>) {
  const params = new URLSearchParams();
  for (const [name, value] of Object.entries(search)) {
    if (typeof value === 'string') {
      params.set(name, value);
    }
  }
  return params.size > 0 ? `?${params.toString()}` : '';
}

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
