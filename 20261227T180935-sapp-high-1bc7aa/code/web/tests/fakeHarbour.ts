import { vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../src/api/schema';

export function aCall(change: Partial<CallResponse> & { id: string; vesselName: string }): CallResponse {
  return {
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
    ...change,
  };
}

const emptyHarbour: BoardResponse = {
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

interface SentRequest {
  method: string;
  path: string;
  query: URLSearchParams;
  body: unknown;
}

interface Answer {
  status: number;
  body: unknown;
}

/** Stands in for the API: keeps a harbour, answers reads from it and records every request. */
export class FakeHarbour {
  board = structuredClone(emptyHarbour);
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  requests: SentRequest[] = [];
  /** Answers given instead of the usual ones, by method and path. */
  answers = new Map<string, () => Answer | Promise<Answer>>();

  constructor() {
    vi.stubGlobal('fetch', (path: string, init?: RequestInit) => this.answer(path, init));
  }

  sent(method: string, path: string): SentRequest[] {
    return this.requests.filter((request) => request.method === method && request.path === path);
  }

  reject(method: string, path: string, status: number, violations?: string[]) {
    this.answers.set(`${method} ${path}`, () => ({ status, body: { status, ...(violations ? { violations } : {}) } }));
  }

  /** Lets a request wait until the returned function gives the answer. */
  hold(method: string, path: string): (answer: Answer) => void {
    let release: (answer: Answer) => void = () => undefined;
    const answer = new Promise<Answer>((resolve) => {
      release = resolve;
    });
    this.answers.set(`${method} ${path}`, () => answer);
    return release;
  }

  private plan(id: string, berth: string, arrival: string): CallResponse {
    const call = this.board.calls.find((candidate) => candidate.id === id);
    if (!call) {
      throw new Error(`There is no call ${id}.`);
    }
    const planned: CallResponse = { ...call, status: 'Planned', plannedBerth: berth, plannedArrival: arrival, revision: call.revision + 1 };
    this.board = { ...this.board, calls: this.board.calls.map((other) => (other.id === id ? planned : other)) };
    return planned;
  }

  private async answer(url: string, init?: RequestInit): Promise<Response> {
    const { pathname: path, searchParams: query } = new URL(url, 'http://harbour');
    const method = init?.method ?? 'GET';
    const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
    this.requests.push({ method, path, query, body });
    const special = this.answers.get(`${method} ${path}`);
    const answer = special ? await special() : { status: 200, body: this.usual(method, path, body) };
    return new Response(JSON.stringify(answer.body), { status: answer.status });
  }

  private usual(method: string, path: string, body: unknown): unknown {
    if (path === '/api/board') {
      return this.board;
    }
    if (path === '/api/day-plan') {
      return method === 'GET' ? this.dayPlan : { calls: (body as DayPlanResponse).stays.map((stay) => this.plan(stay.callId, stay.berth, stay.arrival)) };
    }
    const [, id = '', action] = /^\/api\/calls\/([^/]+)\/(\w+)$/.exec(path) ?? [];
    if (action === 'suggestion') {
      return { slot: this.slot };
    }
    const { berth, arrival } = body as SlotResponse;
    return this.plan(id, berth, arrival);
  }
}
