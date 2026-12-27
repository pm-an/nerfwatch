import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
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
    ...(typeof search.from === 'string' && search.from ? { from: search.from } : {}),
    ...(typeof search.call === 'string' && search.call ? { call: search.call } : {}),
  }),
});

// Plain query strings: the default of the router reads values as JSON, which changes ids that look like numbers.
const parseSearch = (text: string) => Object.fromEntries(new URLSearchParams(text));

function stringifySearch(search: Record<string, unknown>): string {
  const pairs = Object.entries(search).filter((pair): pair is [string, string] => typeof pair[1] === 'string');
  return pairs.length > 0 ? `?${new URLSearchParams(pairs).toString()}` : '';
}

export const createBoardRouter = () =>
  createRouter({ routeTree: rootRoute.addChildren([boardRoute]), parseSearch, stringifySearch });

export const router = createBoardRouter();

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
