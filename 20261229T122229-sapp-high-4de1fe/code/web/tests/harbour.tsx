import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createRouter, RouterProvider } from '@tanstack/react-router';
import { cleanup, render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, vi } from 'vitest';
import type { Board, Call, DayPlan } from '../src/api/client';
import { router } from '../src/router';

export const call = (id: string, vesselName: string, changes: Partial<Call> = {}): Call => ({
  id,
  vesselName,
  length: 80,
  draught: 6.4,
  needsShorePower: false,
  requestedArrival: '2027-03-01T10:00:00Z',
  stayMinutes: 180,
  priority: 2,
  status: 'Waiting',
  plannedBerth: null,
  plannedArrival: null,
  revision: 1,
  ...changes,
});

export const planned = (id: string, vesselName: string, berth: string, arrival: string) =>
  call(id, vesselName, { status: 'Planned', plannedBerth: berth, plannedArrival: arrival, revision: 2 });

export const harbour = (calls: Call[]): Board => ({
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
  ],
  calls,
  closures: [{ id: 'c1', from: '2027-03-01T13:00:00Z', to: '2027-03-01T14:00:00Z', reason: 'Dredging' }],
  tides: [
    { at: '2027-03-01T00:20:00Z', height: 0.6 },
    { at: '2027-03-01T06:30:00Z', height: 4.4 },
    { at: '2027-03-01T12:45:00Z', height: 0.8 },
    { at: '2027-03-01T18:55:00Z', height: 4.2 },
    { at: '2027-03-02T01:05:00Z', height: 0.7 },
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

export interface Sent {
  method: string;
  path: string;
  body: unknown;
}

type Answer = [status: number, body: unknown];

/** Stands in for the API: the board can change between requests, and every write is recorded. */
export class FakeApi {
  board: Board;
  plan: DayPlan = { stays: [], leftOut: [], cost: 0 };
  slot: { berth: string; arrival: string } | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  onWrite: (sent: Sent) => Answer = () => [200, {}];
  onBoard: () => Answer = () => [200, this.board];
  readonly writes: Sent[] = [];
  readonly reads: string[] = [];

  constructor(board: Board) {
    this.board = board;
    vi.stubGlobal('fetch', (url: string, init?: RequestInit) => Promise.resolve(this.answer(url, init)));
  }

  private answer(url: string, init?: RequestInit): Response {
    const method = init?.method ?? 'GET';
    let answer: Answer;
    if (method !== 'GET') {
      const sent = { method, path: url, body: JSON.parse(init?.body as string) as unknown };
      this.writes.push(sent);
      answer = this.onWrite(sent);
    } else {
      this.reads.push(url);
      if (url.startsWith('/api/board')) {
        answer = this.onBoard();
      } else {
        answer = url === '/api/day-plan' ? [200, this.plan] : [200, { slot: this.slot }];
      }
    }
    return new Response(JSON.stringify(answer[1]), { status: answer[0] });
  }
}

export function open(search = '') {
  window.history.pushState({}, '', `/${search}`);
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={client}>
      {/* A router of its own, so that no test sees the address of the one before it. */}
      <RouterProvider router={createRouter({ routeTree: router.routeTree })} />
    </QueryClientProvider>,
  );
  return userEvent.setup();
}

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});
