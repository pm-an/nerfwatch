import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { router } from '../src/router';

/** Opens the application at an address, with a router and a cache of its own. */
export function renderBoard(url = '/?from=2027-03-01T00:00:00Z') {
  const own = createRouter({ routeTree: router.routeTree, history: createMemoryHistory({ initialEntries: [url] }) });
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={own} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), search: () => own.state.location.search };
}

export const chart = () => screen.findByRole('region', { name: 'Harbour chart' });
