import { vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../src/api/schema';

export const MIDNIGHT = '2027-03-01T00:00:00.000Z';

export function call(changes: Partial<CallResponse> = {}): CallResponse {
  return {
    id: 'aurora',
    vesselName: 'Aurora',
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

export function planned(changes: Partial<CallResponse> = {}): CallResponse {
  return call({ status: 'Planned', plannedBerth: 'B', plannedArrival: '2027-03-01T16:45:00Z', revision: 2, ...changes });
}

function seedBoard(): BoardResponse {
  return {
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
      { at: '2027-03-02T07:15:00Z', height: 4.3 },
      { at: '2027-03-02T13:30:00Z', height: 0.9 },
      { at: '2027-03-02T19:40:00Z', height: 4.1 },
      { at: '2027-03-03T01:50:00Z', height: 0.8 },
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

interface SentRequest {
  method: string;
  path: string;
  search: URLSearchParams;
  body: unknown;
}

type Answer = { status: number; body: unknown } | 'offline';

/** Stands in for the API. A test changes the fields; an answer set for a route replaces the normal one. */
export class FakeServer {
  board = seedBoard();
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  readonly requests: SentRequest[] = [];
  private readonly answers = new Map<string, () => Answer | Promise<Answer>>();

  constructor() {
    vi.stubGlobal('fetch', (address: string, options?: RequestInit) => this.receive(address, options));
  }

  on(route: string, answer: () => Answer | Promise<Answer>) {
    this.answers.set(route, answer);
  }

  /** Answers a route with an error until it is restored. */
  fail(route: string, status: number, violations?: string[]) {
    this.on(route, () => ({ status, body: { status, ...(violations ? { violations } : {}) } }));
  }

  restore(route: string) {
    this.answers.delete(route);
  }

  sent(route: string): SentRequest[] {
    return this.requests.filter((request) => `${request.method} ${request.path}` === route);
  }

  private async receive(address: string, options?: RequestInit): Promise<Response> {
    const url = new URL(address, 'http://harbour.test');
    const body: unknown = typeof options?.body === 'string' ? JSON.parse(options.body) : null;
    const request = { method: options?.method ?? 'GET', path: url.pathname, search: url.searchParams, body };
    this.requests.push(request);
    const answer = (await this.answers.get(`${request.method} ${request.path}`)?.()) ?? this.usual(request);
    if (answer === 'offline') {
      throw new TypeError('Failed to fetch');
    }
    return new Response(JSON.stringify(answer.body), { status: answer.status });
  }

  private usual({ method, path }: SentRequest): Answer {
    if (path === '/api/board') {
      return { status: 200, body: structuredClone(this.board) };
    }
    if (path.endsWith('/suggestion')) {
      return { status: 200, body: { slot: this.slot } };
    }
    if (path === '/api/day-plan' && method === 'GET') {
      return { status: 200, body: this.dayPlan };
    }
    return { status: 200, body: {} };
  }
}

/** An answer that a test holds back until it calls finish. */
export function heldAnswer(body: unknown): { answer: () => Promise<Answer>; finish: () => void } {
  let finish = () => {};
  const held = new Promise<Answer>((resolve) => {
    finish = () => {
      resolve({ status: 200, body });
    };
  });
  return { answer: () => held, finish };
}
