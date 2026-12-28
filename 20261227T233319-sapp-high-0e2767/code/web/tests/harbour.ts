import type { BoardResponse, CallResponse, ClosureResponse, DayPlanResponse, SlotResponse } from '../src/api/schema';

export function call(id: string, vesselName: string, changes: Partial<CallResponse> = {}): CallResponse {
  return {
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
  };
}

export function planned(id: string, vesselName: string, plannedBerth: string, plannedArrival: string): CallResponse {
  return call(id, vesselName, { status: 'Planned', plannedBerth, plannedArrival, revision: 2 });
}

export const tides = (
  [
    ['2027-03-01T00:20:00Z', 0.6],
    ['2027-03-01T06:30:00Z', 4.4],
    ['2027-03-01T12:45:00Z', 0.8],
    ['2027-03-01T18:55:00Z', 4.2],
    ['2027-03-02T01:05:00Z', 0.7],
    ['2027-03-02T07:15:00Z', 4.3],
    ['2027-03-02T13:30:00Z', 0.9],
    ['2027-03-02T19:40:00Z', 4.1],
    ['2027-03-03T01:50:00Z', 0.8],
  ] as const
).map(([at, height]) => ({ at, height }));

export const rules = [
  {
    validFrom: '2027-01-01T00:00:00Z',
    channelDepth: 5,
    underKeelClearance: 1,
    berthClearance: 0.3,
    turnaroundMinutes: 30,
    transitMinutes: 60,
  },
];

export const berths = [
  { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
  { code: 'B', length: 90, depth: 5, hasShorePower: false },
  { code: 'C', length: 180, depth: 9, hasShorePower: true },
];

interface ApiRequest {
  method: string;
  path: string;
  query: URLSearchParams;
  body: unknown;
}

type Answer = Response | Promise<Response>;

export function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

/** Stands in for the API. A test changes the state or takes over one kind of request. */
export class FakeHarbour {
  calls: CallResponse[] = [];
  closures: ClosureResponse[] = [];
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  requests: ApiRequest[] = [];
  onBoard: (() => Answer) | undefined;
  onDayPlan: (() => Answer) | undefined;
  onSave: (() => Answer) | undefined;

  get saves() {
    return this.requests.filter((request) => request.method !== 'GET');
  }

  readonly fetch = (address: string, init?: RequestInit): Promise<Response> => {
    const url = new URL(address, 'http://harbour');
    const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
    const request = { method: init?.method ?? 'GET', path: url.pathname, query: url.searchParams, body };
    this.requests.push(request);
    return Promise.resolve(this.answer(request));
  };

  private answer(request: ApiRequest): Answer {
    if (request.method !== 'GET') {
      return this.onSave?.() ?? json({});
    }
    if (request.path === '/api/board') {
      const board: BoardResponse = { berths, calls: this.calls, closures: this.closures, tides, rules };
      return this.onBoard?.() ?? json(board);
    }
    if (request.path === '/api/day-plan') {
      return this.onDayPlan?.() ?? json(this.dayPlan);
    }
    return json({ slot: this.slot });
  }
}

/** An answer that comes when the test says so. */
export function lateAnswer() {
  let send: (answer: Response) => void = () => undefined;
  const promise = new Promise<Response>((resolve) => {
    send = resolve;
  });
  return { promise, send };
}
