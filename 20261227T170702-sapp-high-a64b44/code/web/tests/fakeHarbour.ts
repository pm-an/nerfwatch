import { vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../src/api/schema';

interface Request {
  method: string;
  path: string;
  search: URLSearchParams;
  body: unknown;
}

type Answer = (request: Request) => Response | Promise<Response>;

export const json = (body: unknown, status = 200) => Response.json(body, { status });

export const problem = (status: number, extra: object = {}) => json({ status, title: 'Refused', ...extra }, status);

let lastId = 0;

export function shipCall(vesselName: string, changes: Partial<CallResponse> = {}): CallResponse {
  lastId += 1;
  return {
    id: `00000000-0000-4000-8000-${String(lastId).padStart(12, '0')}`,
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
  };
}

export const plannedCall = (vesselName: string, berth: string, arrival: string, changes: Partial<CallResponse> = {}) =>
  shipCall(vesselName, { status: 'Planned', plannedBerth: berth, plannedArrival: arrival, revision: 2, ...changes });

/** Stands in for the API: answers `fetch` from the state of a small harbour and remembers what was asked. */
export class FakeHarbour {
  readonly requests: Request[] = [];
  readonly board: BoardResponse;
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };

  /** Answers that go before the usual ones, by method and path. */
  readonly instead = new Map<string, Answer>();

  constructor(...calls: CallResponse[]) {
    this.board = {
      calls,
      closures: [],
      berths: [
        { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
        { code: 'B', length: 90, depth: 5, hasShorePower: false },
      ],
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
    vi.stubGlobal('fetch', (address: string, init: RequestInit = {}) => this.answer(address, init));
  }

  sent(method: string) {
    return this.requests.filter((request) => request.method === method);
  }

  /** Changes a call, as another planner would. */
  change(id: string, changes: Partial<CallResponse>) {
    this.board.calls = this.board.calls.map((call) => (call.id === id ? { ...call, ...changes } : call));
  }

  private answer(address: string, init: RequestInit): Promise<Response> {
    const url = new URL(address, 'http://harbour');
    const request: Request = {
      method: init.method ?? 'GET',
      path: url.pathname,
      search: url.searchParams,
      body: typeof init.body === 'string' ? JSON.parse(init.body) : undefined,
    };
    this.requests.push(request);
    const special = this.instead.get(`${request.method} ${request.path}`);
    return Promise.resolve(special ? special(request) : this.usualAnswer(request));
  }

  private usualAnswer({ method, path, body }: Request): Response {
    if (path === '/api/board') {
      return json(this.board);
    }
    if (path === '/api/day-plan') {
      return method === 'GET' ? json(this.dayPlan) : this.saveStays((body as Pick<DayPlanResponse, 'stays'>).stays);
    }
    if (path.endsWith('/suggestion')) {
      return json({ slot: this.slot });
    }
    const callId = path.split('/')[3] ?? '';
    return this.saveStays([{ ...(body as DayPlanResponse['stays'][number]), callId }]);
  }

  private saveStays(stays: DayPlanResponse['stays']) {
    if (stays.some((stay) => this.board.calls.find((call) => call.id === stay.callId)?.revision !== stay.expectedRevision)) {
      return problem(409);
    }
    for (const { callId, berth, arrival, expectedRevision } of stays) {
      this.change(callId, { status: 'Planned', plannedBerth: berth, plannedArrival: arrival, revision: expectedRevision + 1 });
    }
    return json({ calls: this.board.calls });
  }
}
