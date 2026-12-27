import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import type { Board, Call } from '../src/api/client';
import { router } from '../src/router';

export function call(over: Partial<Call> & Pick<Call, 'id' | 'vesselName'>): Call {
  return {
    length: 80,
    draught: 3,
    needsShorePower: false,
    requestedArrival: '2027-03-01T08:00:00Z',
    stayMinutes: 180,
    priority: 1,
    status: 'Waiting',
    plannedBerth: null,
    plannedArrival: null,
    revision: 1,
    ...over,
  };
}

export function harbour(calls: Call[]): Board {
  return {
    berths: [
      { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
      { code: 'B', length: 90, depth: 5, hasShorePower: false },
    ],
    calls,
    closures: [{ id: 'c1', from: '2027-03-02T02:00:00Z', to: '2027-03-02T05:00:00Z', reason: 'Dredging' }],
    tides: [
      { at: '2027-03-01T00:20:00Z', height: 0.6 },
      { at: '2027-03-01T06:30:00Z', height: 4.4 },
      { at: '2027-03-01T12:45:00Z', height: 0.8 },
      { at: '2027-03-01T18:55:00Z', height: 4.2 },
      { at: '2027-03-02T01:05:00Z', height: 0.7 },
    ],
    rules: [
      { validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 },
    ],
  };
}

export interface Sent {
  method: string;
  path: string;
  body: unknown;
}

type Answer = { status?: number; body: unknown } | undefined;

/** Stands in for the API. `answer` handles a request; the board is served from `state` otherwise. */
export function fakeApi(state: { board: Board }, answer: (sent: Sent) => Answer = () => undefined) {
  const sent: Sent[] = [];
  // The router scrolls, which jsdom cannot.
  vi.stubGlobal('scrollTo', () => undefined);
  vi.stubGlobal('fetch', (url: string, init: RequestInit = {}) => {
    const request = {
      method: init.method ?? 'GET',
      path: url,
      body: typeof init.body === 'string' ? (JSON.parse(init.body) as unknown) : undefined,
    };
    sent.push(request);
    const fallback: NonNullable<Answer> = url.startsWith('/api/board')
      ? { body: state.board }
      : { body: { slot: { berth: 'B', arrival: '2027-03-01T16:45:00Z' } } };
    const { status = 200, body } = answer(request) ?? fallback;
    return Promise.resolve(new Response(JSON.stringify(body), { status }));
  });
  return { sent, writes: () => sent.filter((request) => request.method !== 'GET') };
}

export function open(url = '/') {
  // A router of its own, so that no test sees where another one went.
  const app = createRouter({ routeTree: router.routeTree, history: createMemoryHistory({ initialEntries: [url] }) });
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={client}>
      <RouterProvider router={app} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), search: () => app.state.location.search };
}
