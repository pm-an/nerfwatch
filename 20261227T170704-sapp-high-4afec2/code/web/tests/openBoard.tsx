import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import { router as appRouter } from '../src/router';
import type { FakeHarbour } from './harbour';

/** Opens the board at an address, with an API and a cache of its own. */
export function openBoard(harbour: FakeHarbour, address = '/') {
  vi.stubGlobal('fetch', harbour.fetch);
  const router = createRouter({ routeTree: appRouter.routeTree, history: createMemoryHistory({ initialEntries: [address] }) });
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), search: () => router.state.location.search };
}

/** A reply that a test holds back until it wants it. */
export function heldBack() {
  let release: (response: Response) => void = () => undefined;
  const reply = new Promise<Response>((resolve) => { release = resolve; });
  return { reply: () => reply, release: (response: Response) => { release(response); } };
}
