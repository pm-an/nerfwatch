import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render } from '@testing-library/react';
import { vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../src/api/schema';
import { router } from '../src/router';

export interface SentRequest {
  method: string;
  path: string;
  body: unknown;
}

type Answer = { status: number; body: unknown } | 'offline';

export function makeCall(change: Partial<CallResponse> = {}): CallResponse {
  return {
    id: 'aurora',
    vesselName: 'Aurora',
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
    ...change,
  };
}

export function makePlanned(vesselName: string, berth: string, arrival: string, change: Partial<CallResponse> = {}): CallResponse {
  return makeCall({ id: vesselName.toLowerCase(), vesselName, status: 'Planned', plannedBerth: berth, plannedArrival: arrival, ...change });
}

export function makeBoard(calls: CallResponse[]): BoardResponse {
  return {
    berths: [
      { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
      { code: 'B', length: 90, depth: 5, hasShorePower: false },
    ],
    calls,
    closures: [],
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

/** Stands in for the API. A test sets what it knows and which answers come next, and reads what the board sent. */
export class FakeHarbour {
  board = makeBoard([makeCall()]);
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  readonly sent: SentRequest[] = [];
  private readonly planned: { method: string; path: string; answer: Answer | Promise<Answer> }[] = [];

  constructor() {
    vi.stubGlobal('fetch', async (path: string, init: RequestInit = {}) => {
      const request = { method: init.method ?? 'GET', path, body: typeof init.body === 'string' ? (JSON.parse(init.body) as unknown) : undefined };
      this.sent.push(request);
      const answer = await this.takeAnswer(request);
      if (answer === 'offline') {
        throw new TypeError('Failed to fetch');
      }
      return new Response(JSON.stringify(answer.body), { status: answer.status });
    });
  }

  /** The next request for this path gets this answer instead of the usual one. */
  answerNext(method: string, path: string, answer: Answer | Promise<Answer>) {
    this.planned.push({ method, path, answer });
  }

  saves(): SentRequest[] {
    return this.sent.filter((request) => request.method === 'PUT');
  }

  boardPeriods(): string[] {
    return this.sent.filter(({ path }) => path.startsWith('/api/board')).map(({ path }) => new URLSearchParams(path.split('?')[1]).get('from') ?? '');
  }

  private takeAnswer(request: SentRequest): Answer | Promise<Answer> {
    const index = this.planned.findIndex(({ method, path }) => method === request.method && request.path.startsWith(path));
    const [next] = index === -1 ? [] : this.planned.splice(index, 1);
    return next?.answer ?? { status: 200, body: this.usualAnswer(request) };
  }

  private usualAnswer({ method, path }: SentRequest): unknown {
    if (path.startsWith('/api/board')) {
      return this.board;
    }
    if (path.endsWith('/suggestion')) {
      return { slot: this.slot };
    }
    return method === 'GET' ? this.dayPlan : {};
  }
}

export function openBoard(url = '/') {
  const history = createMemoryHistory({ initialEntries: [url] });
  const testRouter = createRouter({ routeTree: router.routeTree, history });
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={testRouter} />
    </QueryClientProvider>,
  );
  return { search: () => new URLSearchParams(history.location.search) };
}

/** An answer that only comes when the test says so. */
export function later() {
  let resolve: (answer: Answer) => void = () => undefined;
  const answer = new Promise<Answer>((done) => {
    resolve = done;
  });
  return {
    answer,
    resolve: (value: Answer) => {
      resolve(value);
    },
  };
}
