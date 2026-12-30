import { vi } from 'vitest';
import type { Board, Call, DayPlan, DayPlanStay, Slot } from '../src/api/client';

export function makeCall(values: Partial<Call> = {}): Call {
  return {
    id: 'aurora',
    vesselName: 'Aurora',
    length: 80,
    draught: 6.4,
    needsShorePower: false,
    requestedArrival: '2027-03-01T10:00:00Z',
    stayMinutes: 180,
    priority: 2,
    status: 'Waiting',
    plannedBerth: null,
    plannedArrival: null,
    revision: 1,
    ...values,
  };
}

export function makeBoard(values: Partial<Board> = {}): Board {
  return {
    berths: [
      { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
      { code: 'B', length: 90, depth: 5, hasShorePower: false },
    ],
    calls: [makeCall()],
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
    ...values,
  };
}

export interface Answer {
  status: number;
  body?: unknown;
}

export interface SentRequest {
  method: string;
  path: string;
  body: unknown;
}

const planned = (call: Call, slot: Slot): Call => ({
  ...call,
  status: 'Planned',
  plannedBerth: slot.berth,
  plannedArrival: slot.arrival,
  revision: call.revision + 1,
});

/** A small harbour that answers like the API and remembers what was sent. */
export class FakeHarbour {
  board = makeBoard();
  slot: Slot | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlan = { stays: [], leftOut: [], cost: 0 };
  /** Answers that replace the usual ones, by method and path, each used once. */
  readonly next = new Map<string, Answer | Promise<Answer>>();
  readonly requests: SentRequest[] = [];

  constructor() {
    vi.stubGlobal('fetch', async (address: string, init?: RequestInit) => {
      const url = new URL(address, 'http://harbour');
      const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
      const request = { method: init?.method ?? 'GET', path: url.pathname + url.search, body };
      this.requests.push(request);
      const { status, body: answer } = await this.answer(request.method, url.pathname, body);
      return new Response(JSON.stringify(answer ?? {}), { status });
    });
  }

  /** Lets the next answer wait until the function that this returns is called with it. */
  hold(key: string): (answer: Answer) => void {
    let release: (answer: Answer) => void = () => undefined;
    this.next.set(
      key,
      new Promise((resolve) => {
        release = resolve;
      }),
    );
    return release;
  }

  sent(method: string): SentRequest[] {
    return this.requests.filter((request) => request.method === method);
  }

  private answer(method: string, path: string, body: unknown): Answer | Promise<Answer> {
    const key = `${method} ${path}`;
    const special = this.next.get(key);
    if (special) {
      this.next.delete(key);
      return special;
    }
    if (method === 'PUT') {
      return { status: 200, body: this.save(path, body as Slot & { stays: DayPlanStay[] }) };
    }
    if (path === '/api/board') {
      return { status: 200, body: this.board };
    }
    return { status: 200, body: path === '/api/day-plan' ? this.dayPlan : { slot: this.slot } };
  }

  private save(path: string, body: Slot & { stays: DayPlanStay[] }): unknown {
    if (path === '/api/day-plan') {
      return { calls: body.stays.map((stay) => this.plan(stay.callId, stay)) };
    }
    return this.plan(path.split('/')[3] ?? '', body);
  }

  private plan(id: string, slot: Slot): Call | undefined {
    this.board = { ...this.board, calls: this.board.calls.map((call) => (call.id === id ? planned(call, slot) : call)) };
    return this.board.calls.find((call) => call.id === id);
  }
}
