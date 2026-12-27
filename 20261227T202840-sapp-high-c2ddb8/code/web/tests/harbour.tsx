import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import type { Board, Call, DayPlan, Slot } from '../src/api/client';
import { router } from '../src/router';

export const call = (vesselName: string, changes: Partial<Call> = {}): Call => ({
  id: `id-${vesselName}`,
  vesselName,
  length: 80,
  draught: 6.4,
  needsShorePower: false,
  requestedArrival: '2027-03-01T10:00:00Z',
  stayMinutes: 180,
  priority: 3,
  status: 'Waiting',
  plannedBerth: null,
  plannedArrival: null,
  revision: 1,
  ...changes,
});

export const planned = (vesselName: string, berth: string, arrival: string) =>
  call(vesselName, { status: 'Planned', plannedBerth: berth, plannedArrival: arrival, revision: 2 });

type Handler = (body: unknown) => Response | Promise<Response>;

export const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status });

/** The API as the board sees it. A test changes the harbour or replaces an answer. */
export class Harbour {
  calls: Call[] = [];
  closures: Board['closures'] = [];
  slot: Slot | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlan = { stays: [], leftOut: [], cost: 0 };
  readonly requests: { request: string; body: unknown }[] = [];
  /** Handlers by method and the end of the path. */
  readonly answers = new Map<string, Handler>();

  constructor() {
    this.answers.set('GET /api/board', () => json(this.board()));
    this.answers.set('GET /suggestion', () => json({ slot: this.slot }));
    this.answers.set('GET /api/day-plan', () => json(this.dayPlan));
    vi.stubGlobal('fetch', (path: string, init: RequestInit = {}) => this.answer(path, init));
  }

  /** What the board sent to change something. */
  get saves() {
    return this.requests.filter(({ request }) => request.startsWith('PUT'));
  }

  private board(): Board {
    return {
      berths: [
        { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
        { code: 'B', length: 90, depth: 5, hasShorePower: false },
      ],
      calls: this.calls,
      closures: this.closures,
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
    };
  }

  private async answer(path: string, init: RequestInit): Promise<Response> {
    const { pathname, search } = new URL(path, 'http://localhost');
    const method = init.method ?? 'GET';
    const body: unknown = typeof init.body === 'string' ? JSON.parse(init.body) : null;
    this.requests.push({ request: `${method} ${pathname}${search}`, body });
    const handler = [...this.answers].find(([key]) => {
      const [knownMethod, end = ''] = key.split(' ');
      return knownMethod === method && pathname.endsWith(end);
    });
    if (!handler) {
      throw new Error(`No answer for ${method} ${pathname}`);
    }
    return handler[1](body);
  }
}

export function openBoard(address = '/?from=2027-03-01T00:00:00Z') {
  const history = createMemoryHistory({ initialEntries: [address] });
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={createRouter({ routeTree: router.routeTree, history })} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), search: () => new URLSearchParams(history.location.search) };
}

export const button = (name: string | RegExp) => screen.findByRole('button', { name });
