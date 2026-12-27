import { vi } from 'vitest';
import type { Board, Call, DayPlan } from '../src/api/client';

export const call = (changes: Partial<Call> = {}): Call => ({
  id: 'skua',
  vesselName: 'Skua',
  length: 80,
  draught: 3,
  needsShorePower: false,
  requestedArrival: '2027-03-01T06:00:00Z',
  stayMinutes: 180,
  priority: 3,
  status: 'Waiting',
  plannedBerth: null,
  plannedArrival: null,
  revision: 1,
  ...changes,
});

export const tern = call({
  id: 'tern',
  vesselName: 'Tern',
  status: 'Planned',
  plannedBerth: 'A',
  plannedArrival: '2027-03-01T06:00:00Z',
});

export const seedBoard = (calls: Call[]): Board => ({
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
  ],
  calls,
  closures: [{ id: 'closure', from: '2027-03-01T13:00:00Z', to: '2027-03-01T14:00:00Z', reason: 'Dredging' }],
  tides: [
    { at: '2027-03-01T00:20:00Z', height: 0.6 },
    { at: '2027-03-01T06:30:00Z', height: 4.4 },
    { at: '2027-03-01T12:45:00Z', height: 0.8 },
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
});

interface Answer {
  status?: number;
  body?: unknown;
}

export interface Sent {
  method: string;
  path: string;
  body: unknown;
}

/** Stands in for the API: the board comes from `calls`, the rest can be set per test. */
export const fakeHarbour = (calls: Call[]) => {
  const harbour = {
    calls,
    sent: [] as Sent[],
    board: undefined as Answer | undefined,
    plan: (): Answer => ({ body: call({ status: 'Planned', plannedBerth: 'B', plannedArrival: '2027-03-01T07:00:00Z', revision: 2 }) }),
    dayPlan: {
      body: {
        stays: [{ callId: 'skua', berth: 'B', arrival: '2027-03-01T07:00:00Z', expectedRevision: 1 }],
        leftOut: [],
        cost: 180,
      } satisfies DayPlan,
    } as Answer,
    save: (): Answer => ({ body: { calls: [] } }),
  };

  const answer = (method: string, path: string): Answer => {
    if (path.startsWith('/api/board')) {
      return harbour.board ?? { body: seedBoard(harbour.calls) };
    }
    if (path.endsWith('/suggestion')) {
      return { body: { slot: { berth: 'B', arrival: '2027-03-01T07:00:00Z' } } };
    }
    if (path === '/api/day-plan') {
      return method === 'GET' ? harbour.dayPlan : harbour.save();
    }
    return harbour.plan();
  };

  vi.stubGlobal('fetch', (path: string, init?: RequestInit) => {
    const method = init?.method ?? 'GET';
    const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
    harbour.sent.push({ method, path, body });
    const { status = 200, body: response = {} } = answer(method, path);
    return Promise.resolve(new Response(JSON.stringify(response), { status }));
  });
  return harbour;
};
