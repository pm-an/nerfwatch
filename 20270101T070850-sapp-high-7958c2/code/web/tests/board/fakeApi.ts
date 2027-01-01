import type { BoardResponse, CallResponse } from '../../src/api/schema';

interface Sent {
  method: string;
  path: string;
  body: unknown;
}

type Answer = Response | Promise<Response>;

export const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status });

export const aurora: CallResponse = {
  id: 'aaaaaaaa-0000-4000-8000-000000000001',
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
};

export const ostara: CallResponse = {
  ...aurora,
  id: 'aaaaaaaa-0000-4000-8000-000000000002',
  vesselName: 'Ostara',
  draught: 4,
  status: 'Planned',
  plannedBerth: 'A',
  plannedArrival: '2027-03-01T08:00:00Z',
  revision: 2,
};

export const pelican: CallResponse = {
  ...ostara,
  id: 'aaaaaaaa-0000-4000-8000-000000000003',
  vesselName: 'Pelican',
  priority: 5,
  status: 'NeedsReplan',
};

export const harbour: BoardResponse = {
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
  ],
  calls: [aurora, ostara],
  closures: [{ id: 'cccccccc-0000-4000-8000-000000000001', from: '2027-03-02T02:00:00Z', to: '2027-03-02T03:00:00Z', reason: 'Dredging' }],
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

/** An answer that comes when the test says so. */
export function later() {
  let resolve: (response: Response) => void = () => undefined;
  const promise = new Promise<Response>((settle) => {
    resolve = settle;
  });
  return { answer: () => promise, resolve };
}

/** Stands in for the API behind fetch. Tests replace the answers they care about. */
export class FakeApi {
  board: () => Answer = () => json(harbour);
  suggestion: () => Answer = () => json({ slot: { berth: 'B', arrival: '2027-03-01T16:45:00Z' } });
  save: () => Answer = () => json(aurora);
  proposal: () => Answer = () => json({ stays: [], leftOut: [], cost: 0 });
  saveDayPlan: () => Answer = () => json({ calls: [] });

  readonly requests: Sent[] = [];

  get saves(): Sent[] {
    return this.requests.filter((request) => request.method === 'PUT');
  }

  readonly fetch = (path: string, init: RequestInit = {}): Promise<Response> => {
    const method = init.method ?? 'GET';
    this.requests.push({ method, path, body: typeof init.body === 'string' ? JSON.parse(init.body) : null });
    return Promise.resolve(this.answer(method, path));
  };

  private answer(method: string, path: string): Answer {
    if (path.startsWith('/api/board?')) {
      return this.board();
    }
    if (path === '/api/day-plan') {
      return method === 'PUT' ? this.saveDayPlan() : this.proposal();
    }
    return path.endsWith('/suggestion') ? this.suggestion() : this.save();
  }
}
