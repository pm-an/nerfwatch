import { vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../src/api/schema';

export const makeCall = (changes: Partial<CallResponse> = {}): CallResponse => ({
  id: 'c1',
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
  rules: [
    { validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 },
  ],
};

interface Sent {
  method: string;
  path: string;
  query: URLSearchParams;
  body: unknown;
}

type Answer = Response | Promise<Response>;

export const answer = (status: number, body: unknown = {}): Response => new Response(JSON.stringify(body), { status });

/** Stands in for the network. The state can change during a test, as a harbour does. */
export class FakeApi {
  board: BoardResponse;
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  readonly sent: Sent[] = [];
  onBoard: () => Answer = () => answer(200, this.board);
  onPropose: () => Answer = () => answer(200, this.dayPlan);
  onSaveCall: () => Answer = () => answer(500);
  onSaveDay: () => Answer = () => answer(500);

  constructor(calls: CallResponse[] = []) {
    this.board = { ...emptyBoard, calls };
    vi.stubGlobal('fetch', (address: string, init: RequestInit) => Promise.resolve(this.answerTo(address, init)));
  }

  get saves(): Sent[] {
    return this.sent.filter(({ method }) => method === 'PUT');
  }

  update(id: string, changes: Partial<CallResponse>): void {
    this.board = { ...this.board, calls: this.board.calls.map((call) => (call.id === id ? { ...call, ...changes } : call)) };
  }

  /** Plans the call as the real API would. */
  plan(id: string, berth: string, arrival: string): Response {
    const revision = (this.board.calls.find((call) => call.id === id)?.revision ?? 0) + 1;
    this.update(id, { status: 'Planned', plannedBerth: berth, plannedArrival: arrival, revision });
    return answer(
      200,
      this.board.calls.find((call) => call.id === id),
    );
  }

  private answerTo(address: string, { method = 'GET', body }: RequestInit): Answer {
    const url = new URL(address, 'http://harbour.test');
    const sentBody: unknown = typeof body === 'string' ? JSON.parse(body) : undefined;
    this.sent.push({ method, path: url.pathname, query: url.searchParams, body: sentBody });
    if (url.pathname === '/api/board') {
      return this.onBoard();
    }
    if (url.pathname === '/api/day-plan') {
      return method === 'PUT' ? this.onSaveDay() : this.onPropose();
    }
    return method === 'PUT' ? this.onSaveCall() : answer(200, { slot: this.slot });
  }
}
