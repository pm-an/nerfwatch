import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { router } from '../src/router';

export const renderBoard = (address = '/?from=2027-03-01T00:00:00Z') => {
  const history = createMemoryHistory({ initialEntries: [address] });
  const app = createRouter({ routeTree: router.routeTree, history });
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={app} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), history };
};
