import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../src/api/schema';

export const seed: BoardResponse = {
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
    { code: 'C', length: 180, depth: 9, hasShorePower: true },
  ],
  calls: [],
  closures: [],
  tides: [
    { at: '2027-03-01T00:20:00Z', height: 0.6 },
    { at: '2027-03-01T06:30:00Z', height: 4.4 },
    { at: '2027-03-01T12:45:00Z', height: 0.8 },
    { at: '2027-03-01T18:55:00Z', height: 4.2 },
    { at: '2027-03-02T01:05:00Z', height: 0.7 },
    { at: '2027-03-02T07:15:00Z', height: 4.3 },
    { at: '2027-03-02T13:30:00Z', height: 0.9 },
    { at: '2027-03-02T19:40:00Z', height: 4.1 },
    { at: '2027-03-03T01:50:00Z', height: 0.8 },
  ],
  rules: [
    { validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 },
  ],
};

export function newCall(changes: Partial<CallResponse> = {}): CallResponse {
  return {
    id: 'call-aurora',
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

export interface Request {
  method: string;
  path: string;
  query: URLSearchParams;
  body: unknown;
}

type Reply = Response | Promise<Response>;

export function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

export function problem(status: number, violations?: string[]): Response {
  return json({ status, violations }, status);
}

/** A harbour behind `fetch`. A test changes its state or replaces the reply to one kind of request. */
export class FakeHarbour {
  board: BoardResponse;
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  readonly requests: Request[] = [];
  readonly replies = new Map<string, () => Reply>();

  constructor(changes: Partial<BoardResponse> = {}) {
    this.board = { ...seed, ...changes };
  }

  /** @param request the method and the last word of the address, such as `PUT plan` */
  sent(request: string): Request[] {
    return this.requests.filter(({ method, path }) => `${method} ${path.split('/').at(-1) ?? ''}` === request);
  }

  readonly fetch = async (input: string, init: RequestInit = {}): Promise<Response> => {
    const { pathname: path, searchParams: query } = new URL(input, 'http://harbour.test');
    const method = init.method ?? 'GET';
    const body: unknown = typeof init.body === 'string' ? JSON.parse(init.body) : undefined;
    this.requests.push({ method, path, query, body });
    const reply = this.replies.get(`${method} ${path.split('/').at(-1) ?? ''}`);
    return reply ? await reply() : this.answer(path);
  };

  /** Plans a call as the API would do it. */
  plan(id: string, berth: string, arrival: string): CallResponse {
    const calls = this.board.calls.map((call): CallResponse =>
      call.id === id ? { ...call, status: 'Planned', plannedBerth: berth, plannedArrival: arrival, revision: call.revision + 1 } : call);
    this.board = { ...this.board, calls };
    return calls.find((call) => call.id === id) ?? newCall();
  }

  private answer(path: string): Response {
    if (path === '/api/board') {
      return json(this.board);
    }
    if (path === '/api/day-plan') {
      return json(this.dayPlan);
    }
    return path.endsWith('/suggestion') ? json({ slot: this.slot }) : problem(404);
  }
}
