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
  priority: 1,
  status: 'Waiting',
  plannedBerth: null,
  plannedArrival: null,
  revision: 1,
  ...changes,
});

const board = (calls: Call[]): Board => ({
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
  ],
  calls,
  closures: [{ id: 'fog', from: '2027-03-01T20:00:00Z', to: '2027-03-01T22:00:00Z', reason: 'Fog bank' }],
  tides: [
    { at: '2027-03-01T00:20:00Z', height: 0.6 },
    { at: '2027-03-01T06:30:00Z', height: 4.4 },
    { at: '2027-03-01T12:45:00Z', height: 0.8 },
    { at: '2027-03-01T18:55:00Z', height: 4.2 },
    { at: '2027-03-02T01:05:00Z', height: 0.7 },
    { at: '2027-03-03T01:50:00Z', height: 0.8 },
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
  url: string;
  body: unknown;
}

interface Answer {
  status: number;
  body: unknown;
}

/** An API in memory. Tests change what it holds or answers. */
export class FakeHarbour {
  calls: Call[] = [call('tern', 'Tern', { priority: 3 })];
  slot: { berth: string; arrival: string } | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlan = { stays: [], leftOut: [], cost: 0 };
  sent: Sent[] = [];
  /** Answers that replace the usual ones, by method and path. */
  failures = new Map<string, Answer>();

  get saves(): Sent[] {
    return this.sent.filter((request) => request.method === 'PUT');
  }

  readonly fetch = (url: string, init?: RequestInit): Promise<Response> => {
    const method = init?.method ?? 'GET';
    const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
    this.sent.push({ method, url, body });
    const { pathname } = new URL(url, 'http://harbour.test');
    const answer = this.failures.get(`${method} ${pathname}`) ?? { status: 200, body: this.answer(method, pathname, body) };
    return Promise.resolve(new Response(JSON.stringify(answer.body), { status: answer.status }));
  };

  private answer(method: string, path: string, body: unknown): unknown {
    if (path === '/api/board') {
      return board(this.calls);
    }
    if (path.endsWith('/suggestion')) {
      return { slot: this.slot };
    }
    if (path === '/api/day-plan') {
      return method === 'GET' ? this.dayPlan : { calls: this.plan((body as { stays: DayPlan['stays'] }).stays) };
    }
    const [, , , id = ''] = path.split('/');
    const { berth, arrival } = body as { berth: string; arrival: string };
    return this.plan([{ callId: id, berth, arrival, expectedRevision: 0 }])[0];
  }

  private plan(stays: DayPlan['stays']): Call[] {
    return stays.map((stay) => {
      const index = this.calls.findIndex((candidate) => candidate.id === stay.callId);
      const current = this.calls[index] ?? call(stay.callId, stay.callId);
      const planned: Call = {
        ...current,
        status: 'Planned',
        plannedBerth: stay.berth,
        plannedArrival: stay.arrival,
        revision: current.revision + 1,
      };
      this.calls[index] = planned;
      return planned;
    });
  }
}

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

export async function open(harbour: FakeHarbour, address = '/') {
  vi.stubGlobal('fetch', harbour.fetch);
  vi.stubGlobal('scrollTo', () => undefined);
  window.history.replaceState(null, '', address);
  // A router of its own, so that nothing of an earlier test's address is left in it.
  const fresh = createRouter({ routeTree: router.routeTree });
  await fresh.load();
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={fresh} />
    </QueryClientProvider>,
  );
  return userEvent.setup();
}
