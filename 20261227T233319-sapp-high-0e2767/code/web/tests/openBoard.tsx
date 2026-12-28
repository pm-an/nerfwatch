import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, RouterProvider } from '@tanstack/react-router';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import { createBoardRouter } from '../src/router';
import { FakeHarbour } from './harbour';

/** Puts a new harbour behind the API of the board. */
export function startHarbour() {
  const harbour = new FakeHarbour();
  vi.stubGlobal('fetch', harbour.fetch);
  return harbour;
}

export function openBoard(search = '') {
  const router = createBoardRouter(createMemoryHistory({ initialEntries: [`/?from=2027-03-01T00:00:00Z${search}`] }));
  return showBoard(router);
}

export function openBoardWithoutPeriod() {
  return showBoard(createBoardRouter(createMemoryHistory({ initialEntries: ['/'] })));
}

function showBoard(router: ReturnType<typeof createBoardRouter>) {
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  return { router, user: userEvent.setup() };
}

export function findButton(name: string | RegExp) {
  return screen.findByRole('button', { name });
}

export function findRegion(name: string) {
  return screen.findByRole('region', { name });
}

export async function findListed(name: string) {
  const list = await screen.findByRole('list', { name });
  return within(list)
    .getAllByRole('listitem')
    .map((item) => item.textContent);
}
