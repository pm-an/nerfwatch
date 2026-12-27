import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { router } from '../src/router';

/** Opens the page at an address, as a planner would. */
export function renderBoard(address = '/') {
  const page = createRouter({ routeTree: router.routeTree, history: createMemoryHistory({ initialEntries: [address] }) });
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={page} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), search: () => page.state.location.search };
}
