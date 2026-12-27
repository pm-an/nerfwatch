import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createBoardRouter } from '../src/router';

export function openBoard(query = '') {
  window.history.replaceState(null, '', `/${query}`);
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={createBoardRouter()} />
    </QueryClientProvider>,
  );
  return userEvent.setup();
}

export const linkValue = (name: string): string | null => new URLSearchParams(window.location.search).get(name);
