import { vi } from 'vitest';
import type { Board, Call } from '../src/api/client';

export function call(changes: Partial<Call> & Pick<Call, 'id' | 'vesselName'>): Call {
  return {
    length: 80,
    draught: 3,
    needsShorePower: false,
    requestedArrival: '2027-03-01T06:00:00Z',
    stayMinutes: 180,
    priority: 1,
    status: 'Waiting',
    plannedBerth: null,
    plannedArrival: null,
    revision: 1,
    ...changes,
  };
}

export function harbour(calls: Call[]): Board {
  const point = (at: string, height: number) => ({ at: `2027-03-${at}:00Z`, height });
  return {
    berths: [
      { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
      { code: 'B', length: 90, depth: 5, hasShorePower: false },
    ],
    calls,
    closures: [{ id: 'fog', from: '2027-03-01T20:00:00Z', to: '2027-03-01T22:00:00Z', reason: 'Dense fog' }],
    tides: [
      point('01T00:20', 0.6),
      point('01T06:30', 4.4),
      point('01T12:45', 0.8),
      point('01T18:55', 4.2),
      point('02T01:05', 0.7),
      point('02T07:15', 4.3),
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

export interface Request {
  method: string;
  path: string;
  body: unknown;
}

type Answer = { status?: number; body: unknown } | Promise<{ status?: number; body: unknown }>;

/** Replaces `fetch`. Every request is kept; `answers` is asked by method and path without the query. */
export function fakeApi(answers: Record<string, (request: Request) => Answer>) {
  const requests: Request[] = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const request = {
      method: init?.method ?? 'GET',
      path: url,
      body: typeof init?.body === 'string' ? (JSON.parse(init.body) as unknown) : undefined,
    };
    requests.push(request);
    const answer = answers[`${request.method} ${url.split('?')[0] ?? ''}`];
    const { status = 200, body } = answer ? await answer(request) : { status: 404, body: {} };
    return new Response(JSON.stringify(body), { status });
  });
  return { requests, sent: (method: string) => requests.filter((request) => request.method === method) };
}
