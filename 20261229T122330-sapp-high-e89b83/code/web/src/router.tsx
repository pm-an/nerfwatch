import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';
import { parseIso } from './time/time';

interface BoardSearch {
  from?: string;
  call?: string;
}

const rootRoute = createRootRoute();

export const boardRoute = createRoute({
  getParentRoute: () => rootRoute,
  path: '/',
  component: BoardPage,
  validateSearch: ({ from, call }: Record<string, unknown>): BoardSearch => ({
    ...(typeof from === 'string' && parseIso(from) !== undefined ? { from } : {}),
    ...(typeof call === 'string' ? { call } : {}),
  }),
});

/** Plain text in the address: the default would read an id of digits as a number and put quotes around it. */
export const router = createRouter({
  routeTree: rootRoute.addChildren([boardRoute]),
  parseSearch: (text) => Object.fromEntries(new URLSearchParams(text)),
  stringifySearch: (search: Record<string, string>) => {
    const text = new URLSearchParams(search).toString();
    return text ? `?${text}` : '';
  },
});

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
