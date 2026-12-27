import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider, createMemoryHistory, createRouter } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { router } from '../src/router';

/** Opens the application at an address and returns what a planner has: a keyboard, a mouse and the address bar. */
export function open(address = '/') {
  const history = createMemoryHistory({ initialEntries: [address] });
  const page = createRouter({ ...router.options, history });
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={page} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), search: () => new URLSearchParams(history.location.search) };
}
