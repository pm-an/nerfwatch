import { vi } from 'vitest';
import type { Board, Call, DayPlan, Slot } from '../src/api/harbour';

export const call = (changes: Partial<Call> & { id: string; vesselName: string }): Call => ({
  length: 80,
  draught: 4,
  needsShorePower: false,
  requestedArrival: '2027-03-01T06:00:00Z',
  stayMinutes: 180,
  priority: 1,
  status: 'Waiting',
  plannedBerth: null,
  plannedArrival: null,
  revision: 1,
  ...changes,
});

export const planned = (id: string, vesselName: string, berth: string, arrival: string): Call =>
  call({ id, vesselName, status: 'Planned', plannedBerth: berth, plannedArrival: arrival, revision: 2 });

const harbour = (calls: Call[]): Board => ({
  berths: [
    { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
    { code: 'B', length: 90, depth: 5, hasShorePower: false },
  ],
  calls,
  closures: [{ id: 'closure', from: '2027-03-02T10:00:00Z', to: '2027-03-02T12:00:00Z', reason: 'Dredging' }],
  tides: [
    { at: '2027-03-01T00:20:00Z', height: 0.6 },
    { at: '2027-03-01T06:30:00Z', height: 4.4 },
    { at: '2027-03-01T12:45:00Z', height: 0.8 },
    { at: '2027-03-01T18:55:00Z', height: 4.2 },
  ],
  rules: [{
    validFrom: '2027-01-01T00:00:00Z',
    channelDepth: 5,
    underKeelClearance: 1,
    berthClearance: 0.3,
    turnaroundMinutes: 30,
    transitMinutes: 60,
  }],
});

interface Answer {
  status: number;
  body: unknown;
}

export const answer = (body: unknown, status = 200): Answer => ({ status, body });

export const refusal = (status: number, violations?: string[]): Answer => answer({ status, violations }, status);

/** A stand-in for the API: answers from state that a test may change at any time. */
export function fakeHarbour(calls: Call[]) {
  const state = {
    calls,
    slot: { berth: 'B', arrival: '2027-03-01T16:45:00Z' } as Slot | null,
    dayPlan: { stays: [], leftOut: [], cost: 0 } as DayPlan,
    board: undefined as Answer | undefined,
    onPlan: undefined as ((id: string, body: { berth: string; arrival: string }) => Answer) | undefined,
    onDayPlan: undefined as (() => Answer) | undefined,
    onSave: undefined as (() => Answer) | undefined,
    requests: [] as { method: string; url: URL; body: unknown }[],
  };

  const accept = (id: string, body: { berth: string; arrival: string }) => {
    const found = state.calls.find((each) => each.id === id) ?? call({ id, vesselName: id });
    const saved: Call = { ...found, status: 'Planned', plannedBerth: body.berth, plannedArrival: body.arrival, revision: found.revision + 1 };
    state.calls = state.calls.map((each) => (each.id === id ? saved : each));
    return answer(saved);
  };

  const route = (method: string, path: string, body: unknown): Answer => {
    const [, , resource, id, action] = path.split('/');
    if (resource === 'board') {
      return state.board ?? answer(harbour(state.calls));
    }

    if (resource === 'day-plan') {
      if (method === 'GET') {
        return state.onDayPlan?.() ?? answer(state.dayPlan);
      }

      return state.onSave?.() ?? answer({ calls: [] });
    }

    if (action === 'suggestion') {
      return answer({ slot: state.slot });
    }

    const plan = body as { berth: string; arrival: string };
    return state.onPlan?.(id ?? '', plan) ?? accept(id ?? '', plan);
  };

  vi.stubGlobal('fetch', (input: string, init?: RequestInit) => {
    const url = new URL(input, 'http://harbour.test');
    const method = init?.method ?? 'GET';
    const body: unknown = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
    state.requests.push({ method, url, body });
    const { status, body: result } = route(method, url.pathname, body);
    return Promise.resolve(new Response(JSON.stringify(result), { status }));
  });

  return Object.assign(state, {
    saves: () => state.requests.filter((request) => request.method === 'PUT'),
  });
}
