import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import { userEvent, type UserEvent } from '@testing-library/user-event';
import { createBoardRouter } from '../src/router';

/** Opens the whole page at an address, as the browser would. */
export function openBoard(address = '/'): UserEvent {
  window.history.replaceState(null, '', address);
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={createBoardRouter()} />
    </QueryClientProvider>,
  );
  return userEvent.setup();
}
