import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, RouterProvider } from '@tanstack/react-router';
import { cleanup, render } from '@testing-library/react';
import { afterEach, vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../src/api/schema';
import { createBoardRouter } from '../src/router';

export interface SentRequest {
  method: string;
  path: string;
  body: unknown;
}

afterEach(cleanup);

type Answer = { status: number; body: unknown } | Error;

export function aCall(changes: Partial<CallResponse> = {}): CallResponse {
  return {
    id: 'a0000000-0000-0000-0000-000000000001',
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
  };
}

export const borealis = aCall({
  id: 'b0000000-0000-0000-0000-000000000002',
  vesselName: 'Borealis',
  status: 'Planned',
  plannedBerth: 'C',
  plannedArrival: '2027-03-01T18:30:00Z',
  revision: 2,
});

export function aBoard(...calls: CallResponse[]): BoardResponse {
  return {
    berths: [
      { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
      { code: 'B', length: 90, depth: 5, hasShorePower: false },
      { code: 'C', length: 180, depth: 9, hasShorePower: true },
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

/** An API whose state a test can change while the board is open. */
export class FakeHarbour {
  board: BoardResponse;
  boardStatus = 200;
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  dayPlanStatus = 200;
  readonly sent: SentRequest[] = [];
  onSave: (request: SentRequest) => Answer | Promise<Answer> = () => ({ status: 200, body: {} });

  constructor(...calls: CallResponse[]) {
    this.board = aBoard(...calls);
  }

  get saves(): SentRequest[] {
    return this.sent.filter((request) => request.method === 'PUT');
  }

  readonly fetch = async (path: string, init: RequestInit): Promise<Response> => {
    const body: unknown = typeof init.body === 'string' ? JSON.parse(init.body) : undefined;
    const request = { method: init.method ?? 'GET', path, body };
    this.sent.push(request);
    const answer = await this.answer(request);
    if (answer instanceof Error) {
      throw answer;
    }
    return new Response(JSON.stringify(answer.body), { status: answer.status });
  };

  private answer(request: SentRequest): Answer | Promise<Answer> {
    if (request.method === 'PUT') {
      return this.onSave(request);
    }
    if (request.path.startsWith('/api/board')) {
      return { status: this.boardStatus, body: this.board };
    }
    return request.path === '/api/day-plan'
      ? { status: this.dayPlanStatus, body: this.dayPlan }
      : { status: 200, body: { slot: this.slot } };
  }
}

export function openBoard(harbour: FakeHarbour, address = '/') {
  vi.stubGlobal('fetch', harbour.fetch);
  vi.stubGlobal('scrollTo', () => undefined);
  const router = createBoardRouter(createMemoryHistory({ initialEntries: [address] }));
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  return router;
}
