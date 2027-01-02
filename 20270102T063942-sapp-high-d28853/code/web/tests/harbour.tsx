import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, createRouter, RouterProvider } from '@tanstack/react-router';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { vi } from 'vitest';
import type { Board, Call, DayPlan, Suggestion } from '../src/api/client';
import { router } from '../src/router';

export const call = (id: string, vesselName: string, changes: Partial<Call> = {}): Call => ({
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
});

const tides: Board['tides'] = [
  ['2027-03-01T00:20:00Z', 0.6],
  ['2027-03-01T06:30:00Z', 4.4],
  ['2027-03-01T12:45:00Z', 0.8],
  ['2027-03-01T18:55:00Z', 4.2],
  ['2027-03-02T01:05:00Z', 0.7],
  ['2027-03-02T07:15:00Z', 4.3],
  ['2027-03-03T01:50:00Z', 0.8],
].map(([at, height]) => ({ at: String(at), height: Number(height) }));

interface Answer {
  status: number;
  body: unknown;
}

/** What the API holds and answers; a test changes it to play the part of the harbour. */
export interface Harbour {
  calls: Call[];
  closures: Board['closures'];
  suggestion: Suggestion;
  dayPlan: DayPlan;
  /** Answers for the next saves, in order; without one a save succeeds. */
  refusals: Answer[];
  boardDown: boolean;
  saves: { path: string; body: unknown }[];
  /** Runs after a save has succeeded, before the board is read again. */
  onSave: () => void;
}

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status });

function board(harbour: Harbour): Board {
  return {
    berths: [
      { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
      { code: 'B', length: 90, depth: 5, hasShorePower: false },
    ],
    calls: harbour.calls,
    closures: harbour.closures,
    tides,
    rules: [{ validFrom: '2027-01-01T00:00:00Z', channelDepth: 5, underKeelClearance: 1, berthClearance: 0.3, turnaroundMinutes: 30, transitMinutes: 60 }],
  };
}

function save(harbour: Harbour, path: string, body: unknown): Response {
  harbour.saves.push({ path, body });
  const refusal = harbour.refusals.shift();
  if (refusal) {
    return json(refusal.body, refusal.status);
  }
  const stays = path === '/api/day-plan'
    ? (body as { stays: DayPlan['stays'] }).stays
    : [{ ...(body as { berth: string; arrival: string }), callId: path.split('/')[3] ?? '' }];
  harbour.calls = harbour.calls.map((known) => {
    const stay = stays.find((candidate) => candidate.callId === known.id);
    return stay ? { ...known, status: 'Planned', plannedBerth: stay.berth, plannedArrival: stay.arrival, revision: known.revision + 1 } : known;
  });
  const saved = path === '/api/day-plan' ? { calls: harbour.calls } : harbour.calls.find((known) => known.id === stays[0]?.callId);
  harbour.onSave();
  return json(saved);
}

function answer(harbour: Harbour, path: string, init: RequestInit | undefined): Response {
  if (init?.method === 'PUT') {
    return save(harbour, path, JSON.parse(init.body as string));
  }
  if (path === '/api/board') {
    return harbour.boardDown ? json({}, 500) : json(board(harbour));
  }
  return json(path === '/api/day-plan' ? harbour.dayPlan : harbour.suggestion);
}

export function harbourWith(changes: Partial<Harbour> = {}): Harbour {
  const harbour: Harbour = {
    calls: [],
    closures: [],
    suggestion: { slot: { berth: 'B', arrival: '2027-03-01T16:45:00Z' } },
    dayPlan: { stays: [], leftOut: [], cost: 0 },
    refusals: [],
    boardDown: false,
    saves: [],
    onSave: () => undefined,
    ...changes,
  };
  // Answers take a moment, as over a network, so that the page renders between them.
  vi.stubGlobal('fetch', async (url: string, init?: RequestInit) => {
    await new Promise((resolve) => setTimeout(resolve, 10));
    return answer(harbour, url.split('?')[0] ?? '', init);
  });
  return harbour;
}

export function openBoard(url = '/') {
  const app = createRouter({ routeTree: router.routeTree, history: createMemoryHistory({ initialEntries: [url] }) });
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <RouterProvider router={app} />
    </QueryClientProvider>,
  );
  return {
    user: userEvent.setup(),
    search: () => new URLSearchParams(app.state.location.searchStr),
    chart: () => screen.findByRole('region', { name: 'Harbour chart' }),
  };
}
