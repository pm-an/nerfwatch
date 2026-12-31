import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import type { Board, Call } from '../src/api/client';
import { createAppRouter } from '../src/router';

export const call = (id: string, vesselName: string, over: Partial<Call> = {}): Call => ({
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
  ...over,
});

export const planned = (id: string, vesselName: string, berth: string, arrival: string) =>
  call(id, vesselName, { status: 'Planned', plannedBerth: berth, plannedArrival: arrival, revision: 2 });

const board = (calls: Call[]): Board => ({
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
  ],
  calls,
  closures: [{ id: 'fog', from: '2027-03-02T05:00:00Z', to: '2027-03-02T06:00:00Z', reason: 'Fog in the approach' }],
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

interface Answer {
  status?: number;
  body?: unknown;
  /** Holds the answer back until this settles. */
  after?: Promise<unknown>;
}

interface Sent {
  method: string;
  url: string;
  body: unknown;
}

/** Answers the board from its calls, and other requests from what a test has queued for them. */
export class FakeApi {
  calls: Call[];
  readonly sent: Sent[] = [];
  private readonly queued = new Map<string, Answer[]>();

  constructor(calls: Call[]) {
    this.calls = calls;
    vi.stubGlobal('fetch', (url: string, init: RequestInit) => this.answer(url, init));
  }

  on(route: string, ...answers: Answer[]) {
    this.queued.set(route, answers);
  }

  writes() {
    return this.sent.filter((request) => request.method !== 'GET');
  }

  private async answer(url: string, init: RequestInit) {
    const method = init.method ?? 'GET';
    const path = url.split('?')[0] ?? url;
    this.sent.push({ method, url, body: typeof init.body === 'string' ? JSON.parse(init.body) : undefined });
    const queue = this.queued.get(`${method} ${path}`);
    const answer = (queue && queue.length > 1 ? queue.shift() : queue?.[0]) ?? this.usual(method, path);
    await answer.after;
    return new Response(JSON.stringify(answer.body ?? {}), { status: answer.status ?? 200 });
  }

  private usual(method: string, path: string): Answer {
    if (method === 'GET' && path === '/api/board') {
      return { body: board(this.calls) };
    }

    if (path.endsWith('/suggestion')) {
      return { body: { slot: { berth: 'B', arrival: '2027-03-01T16:45:00Z' } } };
    }

    return { status: 500 };
  }
}

export function openBoard(url = '/') {
  const router = createAppRouter(createMemoryHistory({ initialEntries: [url] }));
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), router };
}
