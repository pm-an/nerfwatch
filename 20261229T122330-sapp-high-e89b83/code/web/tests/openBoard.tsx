import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { router } from '../src/router';

export function openBoard(address = '/') {
  const history = createMemoryHistory({ initialEntries: [address] });
  const own = createRouter({ ...router.options, history });
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={own} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), search: () => new URLSearchParams(history.location.search) };
}
