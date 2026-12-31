import { vi } from 'vitest';
import type { BoardResponse, CallResponse, DayPlanResponse } from '../src/api/schema';

/** The seed of the specification as far as the board shows it. */
export function seedBoard(calls: CallResponse[] = []): BoardResponse {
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

export function makeCall(change: Partial<CallResponse> = {}): CallResponse {
  return {
    id: 'vega',
    vesselName: 'Vega',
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
    ...change,
  };
}

export function makePlannedCall(change: Partial<CallResponse> = {}): CallResponse {
  return makeCall({ status: 'Planned', plannedBerth: 'B', plannedArrival: '2027-03-01T16:45:00Z', revision: 2, ...change });
}

interface SentRequest {
  method: string;
  url: URL;
  body: unknown;
}

type Answer = Response | Promise<Response>;

export function json(body: unknown, status = 200): Response {
  return Response.json(body, { status });
}

/** An API of which a test can change every answer while the board runs. */
export function startFakeApi(calls: CallResponse[] = [makeCall()]) {
  const sent: SentRequest[] = [];
  const dayPlan: DayPlanResponse = { stays: [], leftOut: [], cost: 0 };
  const api = {
    sent,
    board: seedBoard(calls),
    dayPlan,
    onBoard: (): Answer => json(api.board),
    onSuggestion: (): Answer => json({ slot: { berth: 'B', arrival: '2027-03-01T16:45:00Z' } }),
    onPlan: (): Answer => json({}),
    onPropose: (): Answer => json(api.dayPlan),
    onAccept: (): Answer => json({ calls: [] }),
    saves: () => sent.filter((request) => request.method === 'PUT'),
  };
  vi.stubGlobal('fetch', (input: string, init: RequestInit = {}) => {
    const url = new URL(input, 'http://harbour.test');
    const method = init.method ?? 'GET';
    sent.push({ method, url, body: typeof init.body === 'string' ? JSON.parse(init.body) : undefined });
    return Promise.resolve(answer(url.pathname, method));
  });

  function answer(path: string, method: string): Answer {
    if (path === '/api/board') {
      return api.onBoard();
    }
    if (path === '/api/day-plan') {
      return method === 'PUT' ? api.onAccept() : api.onPropose();
    }
    return path.endsWith('/suggestion') ? api.onSuggestion() : api.onPlan();
  }

  return api;
}
