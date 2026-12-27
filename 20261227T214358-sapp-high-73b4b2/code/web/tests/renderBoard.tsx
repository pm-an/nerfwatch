import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, RouterProvider } from '@tanstack/react-router';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createAppRouter } from '../src/router';

export function renderBoard(url = '/') {
  const router = createAppRouter(createMemoryHistory({ initialEntries: [url] }));
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  return {
    user: userEvent.setup(),
    search: () => new URLSearchParams(router.state.location.searchStr),
  };
}

export const chart = async () => within(await screen.findByRole('region', { name: 'Harbour chart' }));

export const list = async (name: string) => within(await screen.findByRole('list', { name }));
