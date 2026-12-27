import { vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse, SaveDayPlanCommand, SlotResponse } from '../src/api/schema';

export function makeCall(id: string, vesselName: string, more: Partial<CallResponse> = {}): CallResponse {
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
    ...more,
  };
}

export function makeBoard(calls: CallResponse[] = []): BoardResponse {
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

export interface Answer {
  status: number;
  body: unknown;
}

export interface SentRequest {
  method: string;
  path: string;
  query: URLSearchParams;
  body: unknown;
}

/** An API in memory that plans what it is told, unless a test gives another answer. */
export class FakeHarbour {
  board: BoardResponse;
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  readonly requests: SentRequest[] = [];
  /** Answers instead of the normal ones, by the start of "METHOD /path". Each is used once. */
  readonly #answers: { start: string; answer: Answer | Promise<Answer> }[] = [];

  constructor(calls: CallResponse[] = []) {
    this.board = makeBoard(calls);
    vi.stubGlobal('fetch', (path: string, init?: RequestInit) => this.#answer(path, init));
  }

  answerOnce(start: string, answer: Promise<Answer> | Answer): void {
    this.#answers.push({ start, answer });
  }

  /** Refuses the next matching request with a problem document. */
  refuseOnce(start: string, status: number, violations?: string[]): void {
    this.answerOnce(start, { status, body: { status, ...(violations ? { violations } : {}) } });
  }

  /** Holds the next matching request back until the returned function gives its answer. */
  holdOnce(start: string): (answer: Answer) => void {
    let finish: (answer: Answer) => void = () => undefined;
    this.answerOnce(start, new Promise((resolve) => {
      finish = resolve;
    }));
    return finish;
  }

  sent(method: string): SentRequest[] {
    return this.requests.filter((request) => request.method === method);
  }

  change(id: string, change: Partial<CallResponse>): CallResponse {
    const calls = this.board.calls.map((call) => (call.id === id ? { ...call, ...change, revision: call.revision + 1 } : call));
    this.board = { ...this.board, calls };
    const changed = calls.find((call) => call.id === id);
    if (!changed) {
      throw new Error(`There is no call ${id}.`);
    }

    return changed;
  }

  async #answer(path: string, init?: RequestInit): Promise<Response> {
    const url = new URL(path, 'http://harbour.test');
    const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
    const request = { method: init?.method ?? 'GET', path: url.pathname, query: url.searchParams, body };
    this.requests.push(request);
    const index = this.#answers.findIndex(({ start }) => `${request.method} ${request.path}`.startsWith(start));
    const special = index >= 0 ? this.#answers.splice(index, 1)[0] : undefined;
    const { status, body: answer } = special ? await special.answer : { status: 200, body: this.#carryOut(request) };
    return new Response(JSON.stringify(answer), { status });
  }

  #carryOut({ method, path, body }: SentRequest): unknown {
    if (path === '/api/board') {
      return this.board;
    }

    if (path === '/api/day-plan') {
      return method === 'GET' ? this.dayPlan : { calls: (body as SaveDayPlanCommand).stays.map((stay) => this.#plan(stay.callId, stay)) };
    }

    return path.endsWith('/suggestion') ? { slot: this.slot } : this.#plan(path.split('/')[3] ?? '', body as SlotResponse);
  }

  #plan(id: string, slot: SlotResponse): CallResponse {
    return this.change(id, { status: 'Planned', plannedBerth: slot.berth, plannedArrival: slot.arrival });
  }
}
