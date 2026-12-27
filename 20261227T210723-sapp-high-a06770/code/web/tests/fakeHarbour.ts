import { vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse } from '../src/api/schema';

export function call(id: string, vesselName: string, changes: Partial<CallResponse> = {}): CallResponse {
  return {
    id,
    vesselName,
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
    ...changes,
  };
}

export const planned = call('planned', 'Aurora', {
  status: 'Planned',
  plannedBerth: 'A',
  plannedArrival: '2027-03-01T06:00:00Z',
  revision: 2,
});

export function harbour(calls: CallResponse[] = [planned, call('tern', 'Tern')]): BoardResponse {
  return {
    berths: [
      { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
      { code: 'B', length: 90, depth: 5, hasShorePower: false },
    ],
    calls,
    closures: [{ id: 'closure', from: '2027-03-01T20:00:00Z', to: '2027-03-01T22:00:00Z', reason: 'Dredging' }],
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
  };
}

export interface Sent {
  method: string;
  url: string;
  body: unknown;
}

export interface Answer {
  status?: number;
  body: unknown;
}

export interface Fake {
  board: BoardResponse;
  suggestion: unknown;
  proposal: DayPlanResponse;
  /** The answers to saves, in turn; without one a save succeeds. */
  saves: Answer[];
  boardStatus: number;
  sent: Sent[];
}

/** Replaces fetch with a harbour that lives in the test. */
export function fakeApi(changes: Partial<Fake> = {}): Fake {
  const fake: Fake = {
    board: harbour(),
    suggestion: { slot: { berth: 'B', arrival: '2027-03-01T16:45:00Z' } },
    proposal: { stays: [], leftOut: [], cost: 0 },
    saves: [],
    boardStatus: 200,
    sent: [],
    ...changes,
  };
  const answer = (method: string, url: string): Answer => {
    if (method === 'PUT') {
      return fake.saves.shift() ?? { body: url.includes('day-plan') ? { calls: [] } : { ...planned, revision: 3 } };
    }
    if (url.startsWith('/api/board')) {
      return { status: fake.boardStatus, body: structuredClone(fake.board) };
    }
    return { body: url.endsWith('/suggestion') ? fake.suggestion : fake.proposal };
  };
  vi.stubGlobal('fetch', (url: string, init: RequestInit = {}) => {
    const method = init.method ?? 'GET';
    fake.sent.push({ method, url, body: typeof init.body === 'string' ? JSON.parse(init.body) : undefined });
    const { status = 200, body } = answer(method, url);
    return Promise.resolve(new Response(JSON.stringify(body), { status }));
  });
  return fake;
}

export const saves = (fake: Fake) => fake.sent.filter((request) => request.method === 'PUT');
