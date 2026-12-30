import { vi } from 'vitest';
import type { Board, Call, DayPlan, Slot } from '../src/api/client';

export function call(vesselName: string, changes: Partial<Call> = {}): Call {
  return {
    id: vesselName.toLowerCase().replaceAll(' ', '-'),
    vesselName,
    length: 80,
    draught: 4,
    needsShorePower: false,
    requestedArrival: '2027-03-01T08:00:00Z',
    stayMinutes: 180,
    priority: 1,
    status: 'Waiting',
    plannedBerth: null,
    plannedArrival: null,
    revision: 1,
    ...changes,
  };
}

export interface Sent {
  method: string;
  path: string;
  query: URLSearchParams;
  body: unknown;
}

function answer(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), { status });
}

/** A server that keeps calls in memory. A test sets `refuse` to make the next save fail. */
export class FakeHarbour {
  calls: Call[] = [];
  slot: Slot | null = { berth: 'A', arrival: '2027-03-01T09:00:00Z' };
  proposal: DayPlan = { stays: [], leftOut: [], cost: 0 };
  refuse: { status: number; violations?: string[] } | null = null;
  down = false;
  readonly sent: Sent[] = [];

  install(): void {
    vi.stubGlobal('fetch', (url: string, init: RequestInit = {}) => {
      const { pathname, searchParams } = new URL(url, 'http://harbour.test');
      const request = {
        method: init.method ?? 'GET',
        path: pathname,
        query: searchParams,
        body: typeof init.body === 'string' ? (JSON.parse(init.body) as unknown) : undefined,
      };
      this.sent.push(request);
      return Promise.resolve(this.handle(request));
    });
  }

  saves(): Sent[] {
    return this.sent.filter((request) => request.method === 'PUT');
  }

  private handle({ method, path, body }: Sent): Response {
    if (this.down) {
      return answer({}, 500);
    }

    if (method === 'PUT') {
      return this.save(path, body);
    }

    if (path === '/api/board') {
      return answer(this.board());
    }

    return answer(path === '/api/day-plan' ? this.proposal : { slot: this.slot });
  }

  private save(path: string, body: unknown): Response {
    if (this.refuse) {
      const { status, violations } = this.refuse;
      this.refuse = null;
      // A conflict means that somebody else has moved the call on.
      if (status === 409) {
        this.calls = this.calls.map((known) => ({ ...known, revision: known.revision + 1 }));
      }

      return answer({ status, violations }, status);
    }

    const stays =
      path === '/api/day-plan'
        ? (body as { stays: DayPlan['stays'] }).stays
        : [{ ...(body as { berth: string; arrival: string }), callId: path.split('/')[3] ?? '' }];
    for (const stay of stays) {
      this.calls = this.calls.map((known) =>
        known.id === stay.callId
          ? { ...known, status: 'Planned', plannedBerth: stay.berth, plannedArrival: stay.arrival, revision: known.revision + 1 }
          : known,
      );
    }

    return answer(path === '/api/day-plan' ? { calls: this.calls } : this.calls.find((known) => known.id === stays[0]?.callId));
  }

  private board(): Board {
    return {
      berths: [
        { code: 'A', length: 120, depth: 6.5, hasShorePower: true },
        { code: 'B', length: 90, depth: 5, hasShorePower: false },
      ],
      calls: this.calls,
      closures: [{ id: 'c1', from: '2027-03-02T10:00:00Z', to: '2027-03-02T11:00:00Z', reason: 'Dredging' }],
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
  }
}
