import { vi } from 'vitest';
import type { Board, Call } from '../src/api/client';

export const tern: Call = {
  id: '11111111-1111-1111-1111-111111111111', vesselName: 'Tern', length: 80, draught: 6.4, needsShorePower: false,
  requestedArrival: '2027-03-01T10:00:00Z', stayMinutes: 180, priority: 3, status: 'Waiting', plannedBerth: null, plannedArrival: null, revision: 1,
};

export const skua: Call = {
  ...tern, id: '22222222-2222-2222-2222-222222222222', vesselName: 'Skua', priority: 1,
  status: 'Planned', plannedBerth: 'C', plannedArrival: '2027-03-01T05:00:00Z', revision: 2,
};

export const board = (calls: Call[] = [tern, skua]): Board => ({
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
    { code: 'C', length: 180, depth: 9, hasShorePower: true },
  ],
  calls,
  closures: [{ id: 'closure', from: '2027-03-01T13:00:00Z', to: '2027-03-01T14:00:00Z', reason: 'Dredging' }],
  tides: [
    { at: '2027-03-01T00:20:00Z', height: 0.6 }, { at: '2027-03-01T06:30:00Z', height: 4.4 },
    { at: '2027-03-01T12:45:00Z', height: 0.8 }, { at: '2027-03-01T18:55:00Z', height: 4.2 },
  ],
  rules: [{ validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 }],
});

export interface Answer {
  status?: number;
  body?: unknown;
}

export interface Sent {
  method: string;
  url: string;
  body: unknown;
}

type Respond = () => Answer | Promise<Answer>;

/** Stands in for the API: answers by method and path, and keeps what was sent. */
export function fakeHarbour(routes: Record<string, Respond> = {}) {
  const all: Record<string, Respond> = {
    'GET /api/board': () => ({ body: board() }),
    [`GET /api/calls/${tern.id}/suggestion`]: () => ({ body: { slot: { berth: 'B', arrival: '2027-03-01T16:45:00Z' } } }),
    ...routes,
  };
  const sent: Sent[] = [];
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    const method = init?.method ?? 'GET';
    sent.push({ method, url, body: typeof init?.body === 'string' ? (JSON.parse(init.body) as unknown) : undefined });
    const respond = all[`${method} ${url.split('?')[0] ?? url}`];
    const { status = 200, body = {} } = respond ? await respond() : { status: 404 };
    return new Response(JSON.stringify(body), { status });
  });

  return { sent, saves: () => sent.filter((request) => request.method !== 'GET') };
}
