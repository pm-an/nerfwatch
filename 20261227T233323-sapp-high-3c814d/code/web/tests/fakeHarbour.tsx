import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider } from '@tanstack/react-router';
import { act, render } from '@testing-library/react';
import { vi } from 'vitest';
import type { BoardResponse, CallResponse } from '../src/api/schema';
import { router } from '../src/router';

export const call = (id: string, vesselName: string, more: Partial<CallResponse> = {}): CallResponse => ({
  id,
  vesselName,
  length: 80,
  draught: 4,
  needsShorePower: false,
  requestedArrival: '2027-03-01T10:00:00Z',
  stayMinutes: 180,
  priority: 2,
  status: 'Waiting',
  plannedBerth: null,
  plannedArrival: null,
  revision: 1,
  ...more,
});

export const planned = (id: string, vesselName: string, arrival: string): CallResponse =>
  call(id, vesselName, { status: 'Planned', plannedBerth: 'B', plannedArrival: arrival, revision: 2 });

export const harbour = (calls: CallResponse[]): BoardResponse => ({
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
  ],
  calls,
  closures: [{ id: 'c1', from: '2027-03-02T06:00:00Z', to: '2027-03-02T08:00:00Z', reason: 'Dredging' }],
  tides: [
    { at: '2027-03-01T00:20:00Z', height: 0.6 },
    { at: '2027-03-01T06:30:00Z', height: 4.4 },
    { at: '2027-03-01T12:45:00Z', height: 0.8 },
    { at: '2027-03-01T18:55:00Z', height: 4.2 },
  ],
  rules: [
    {
      validFrom: '2027-01-01T00:00:00Z',
      channelDepth: 5,
      underKeelClearance: 1,
      berthClearance: 0.3,
      turnaroundMinutes: 30,
      transitMinutes: 60,
    },
  ],
});

export interface Answer {
  status?: number;
  body?: unknown;
}

export type Route = (body: unknown) => Answer | Promise<Answer>;

export interface Sent {
  request: string;
  body: unknown;
}

/** Answers `METHOD /path` from the given routes and keeps what was asked. */
export function fakeApi(routes: Record<string, Route>): Sent[] {
  const sent: Sent[] = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const request = `${init?.method ?? 'GET'} ${url.split('?')[0] ?? ''}`;
    const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
    sent.push({ request: `${init?.method ?? 'GET'} ${url}`, body });
    const answer = await (routes[request]?.(body) ?? { status: 404, body: {} });
    return new Response(JSON.stringify(answer.body ?? {}), { status: answer.status ?? 200 });
  });
  return sent;
}

export async function open(path: string) {
  // The app has one router, which must be told of the new address while nothing is mounted.
  router.history.push(path);
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  await act(() => router.load());
}
