import { vi } from 'vitest';
import type { BoardResponse, CallResponse, ClosureResponse, DayPlanResponse, SaveDayPlanCommand, SlotResponse } from '../src/api/schema';

export function call(id: string, vesselName: string, changes: Partial<CallResponse> = {}): CallResponse {
  return {
    id,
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

export function planned(id: string, vesselName: string, plannedBerth: string, plannedArrival: string): CallResponse {
  return call(id, vesselName, { status: 'Planned', plannedBerth, plannedArrival, revision: 2 });
}

type Answer = Response | Promise<Response>;

export const answer = (body: unknown, status = 200): Response => Response.json(body, { status });

/** An answer that comes when the test says so. */
export function pendingAnswer() {
  let resolve: (response: Response) => void = () => undefined;
  const promise = new Promise<Response>((settle) => {
    resolve = settle;
  });
  return {
    promise,
    resolve: (response: Response) => {
      resolve(response);
    },
  };
}

/** A small harbour behind fetch. A test changes its state, or puts an answer of its own in front. */
export class FakeApi {
  calls: CallResponse[] = [];
  closures: ClosureResponse[] = [];
  slot: SlotResponse | null = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };
  dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  readonly requests: { method: string; path: string; query: URLSearchParams; body: unknown }[] = [];
  private readonly prepared = new Map<string, Answer[]>();

  constructor() {
    vi.stubGlobal('fetch', (address: string, init?: RequestInit) => this.handle(address, init));
  }

  /** The next answer to a request such as "PUT /api/day-plan". */
  answerOnce(request: string, response: Answer): void {
    this.prepared.set(request, [...(this.prepared.get(request) ?? []), response]);
  }

  sent(method: string): unknown[] {
    return this.requests.filter((request) => request.method === method).map((request) => request.body);
  }

  private async handle(address: string, init?: RequestInit): Promise<Response> {
    const { pathname, searchParams } = new URL(address, 'http://harbour.test');
    const method = init?.method ?? 'GET';
    const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
    this.requests.push({ method, path: pathname, query: searchParams, body });
    return (await this.prepared.get(`${method} ${pathname}`)?.shift()) ?? this.serve(method, pathname, body);
  }

  private serve(method: string, path: string, body: unknown): Response {
    if (path === '/api/board') {
      return answer(this.board());
    }
    if (path === '/api/day-plan') {
      return method === 'GET' ? answer(this.dayPlan) : this.saveAll(body as SaveDayPlanCommand);
    }
    const [, , , id = '', part] = path.split('/');
    return part === 'suggestion' ? answer({ slot: this.slot }) : answer(this.save(id, body as SlotResponse));
  }

  private saveAll({ stays }: SaveDayPlanCommand): Response {
    return answer({ calls: stays.map((stay) => this.save(stay.callId, stay)) });
  }

  private save(id: string, slot: SlotResponse): CallResponse | undefined {
    this.calls = this.calls.map((known) =>
      known.id === id ? { ...known, status: 'Planned', plannedBerth: slot.berth, plannedArrival: slot.arrival, revision: known.revision + 1 } : known,
    );
    return this.calls.find((known) => known.id === id);
  }

  private board(): BoardResponse {
    return {
      berths: [
        { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
        { code: 'B', length: 90, depth: 5, hasShorePower: false },
      ],
      calls: this.calls,
      closures: this.closures,
      tides: [
        { at: '2027-03-01T00:20:00Z', height: 0.6 },
        { at: '2027-03-01T06:30:00Z', height: 4.4 },
        { at: '2027-03-01T12:45:00Z', height: 0.8 },
        { at: '2027-03-01T18:55:00Z', height: 4.2 },
        { at: '2027-03-02T01:05:00Z', height: 0.7 },
      ],
      rules: [{ validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 }],
    };
  }
}
