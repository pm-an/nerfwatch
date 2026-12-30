import { createRootRoute, createRoute, createRouter } from '@tanstack/react-router';
import { BoardPage } from './board/BoardPage';

export function createAppRouter() {
  const rootRoute = createRootRoute();
  const boardRoute = createRoute({
    getParentRoute: () => rootRoute,
    path: '/',
    component: BoardPage,
    validateSearch: (search: Record<string, unknown>): { from?: string; call?: string } => ({
      ...(typeof search.from === 'string' ? { from: search.from } : {}),
      ...(typeof search.call === 'string' ? { call: search.call } : {}),
    }),
  });
  return createRouter({ routeTree: rootRoute.addChildren([boardRoute]) });
}

declare module '@tanstack/react-router' {
  interface Register {
    router: ReturnType<typeof createAppRouter>;
  }
}
