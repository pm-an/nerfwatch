import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider } from '@tanstack/react-router';
import { cleanup, render } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { afterEach, vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../src/api/schema';
import { createBoardRouter } from '../src/router';

afterEach(() => {
  cleanup();
  vi.useRealTimers();
  vi.unstubAllGlobals();
});

export const aCall = (changes: Partial<CallResponse> = {}): CallResponse => ({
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
  ...changes,
});

export const aPlannedCall = (changes: Partial<CallResponse> = {}) =>
  aCall({ id: 'tern', vesselName: 'Tern', status: 'Planned', plannedBerth: 'B', plannedArrival: '2027-03-01T16:45:00Z', revision: 2, ...changes });

const emptyBoard: BoardResponse = {
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
  ],
  calls: [],
  closures: [],
  tides: [
    { at: '2027-03-01T00:20:00Z', height: 0.6 },
    { at: '2027-03-01T06:30:00Z', height: 4.4 },
    { at: '2027-03-01T12:45:00Z', height: 0.8 },
    { at: '2027-03-01T18:55:00Z', height: 4.2 },
    { at: '2027-03-02T01:05:00Z', height: 0.7 },
  ],
  rules: [{ validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 }],
};

interface SentRequest {
  method: string;
  path: string;
  query: URLSearchParams;
  body: unknown;
}

/** An API in memory. Tests change its fields to change what it answers. */
export class FakeHarbour {
  board: BoardResponse;
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  /** Runs before the answer. A returned response replaces it. */
  intercept: (request: SentRequest) => Response | Promise<Response | undefined> | undefined = () => undefined;
  readonly requests: SentRequest[] = [];

  constructor(board: Partial<BoardResponse> = {}) {
    this.board = { ...emptyBoard, ...board };
  }

  sent(method: string, path: string) {
    return this.requests.filter((request) => request.method === method && request.path === path);
  }

  readonly fetch = async (input: string, init: RequestInit = {}): Promise<Response> => {
    const url = new URL(input, 'http://harbour.test');
    const body: unknown = typeof init.body === 'string' ? JSON.parse(init.body) : undefined;
    const request = { method: init.method ?? 'GET', path: url.pathname, query: url.searchParams, body };
    this.requests.push(request);
    return (await this.intercept(request)) ?? Response.json(this.answer(request));
  };

  private answer({ method, path }: SentRequest): unknown {
    if (path === '/api/board') {
      return this.board;
    }

    if (path === '/api/day-plan') {
      return method === 'GET' ? this.dayPlan : { calls: [] };
    }

    return path.endsWith('/suggestion') ? { slot: this.slot } : aPlannedCall();
  }
}

export const problem = (status: number, violations?: string[]) => Response.json({ status, violations }, { status });

/** An answer that waits until the test lets it go. */
export function held() {
  let release: () => void = () => undefined;
  const released = new Promise<undefined>((resolve) => {
    release = () => {
      resolve(undefined);
    };
  });
  return {
    released,
    release: () => {
      release();
    },
  };
}

export function openBoard(harbour: FakeHarbour, address = '/') {
  vi.stubGlobal('fetch', harbour.fetch);
  window.history.replaceState(null, '', address);
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={createBoardRouter()} />
    </QueryClientProvider>,
  );
  return userEvent.setup();
}
