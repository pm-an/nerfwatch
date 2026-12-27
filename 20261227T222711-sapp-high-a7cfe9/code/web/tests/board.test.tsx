import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, fakeApi, harbour, open } from './harbour';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const planned = call({ id: 'p', vesselName: 'Planned Petrel', status: 'Planned', plannedBerth: 'A', plannedArrival: '2027-03-01T16:45:00Z' });
const waiting = call({ id: 'w', vesselName: 'Waiting Wren', priority: 3 });

describe('the board', () => {
  it('opens on the day of the earliest wish and shows bars, lists, closures and the tide', async () => {
    const api = fakeApi({ board: harbour([planned, waiting]) });
    open();

    const chart = await screen.findByRole('region', { name: 'Harbour chart' });
    expect(api.sent.at(-1)?.path).toContain('from=2027-03-01T00%3A00%3A00.000Z&to=2027-03-03T00%3A00%3A00.000Z');
    expect(within(chart).getByRole('button', { name: 'Planned Petrel, berth A, 1 Mar 16:45' })).toBeVisible();
    expect(within(chart).getByText('Dredging')).toBeVisible();
    expect(within(chart).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
    const list = screen.getByRole('list', { name: 'Waiting' });
    expect(within(list).getByRole('button', { name: /Waiting Wren.*Priority 3/ })).toBeVisible();
    expect(screen.getByRole('list', { name: 'Needs a new plan' })).toHaveTextContent('Nothing here');
  });

  it('moves a day at a time and keeps the start in the URL', async () => {
    fakeApi({ board: harbour([planned]) });
    const { user, search } = open('/?from=2027-03-01T00:00:00Z');
    await screen.findByRole('region', { name: 'Harbour chart' });

    await user.click(screen.getByRole('button', { name: 'Later' }));

    await waitFor(() => {
      expect(search().from).toBe('2027-03-02T00:00:00.000Z');
    });
  });

  it('says that it could not load and tries again', async () => {
    let broken = true;
    fakeApi({ board: harbour([]) }, () => (broken ? { status: 500, body: {} } : undefined));
    const { user } = open();
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    broken = false;
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeVisible();
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});

describe('planning a call', () => {
  it('shows the suggestion of the chosen call and saves it when accepted', async () => {
    const api = fakeApi({ board: harbour([waiting]) }, (sent) =>
      sent.method === 'PUT' ? { body: { ...waiting, status: 'Planned', plannedBerth: 'B', plannedArrival: '2027-03-01T16:45:00Z', revision: 2 } } : undefined,
    );
    const { user, search } = open();

    await user.click(await screen.findByRole('button', { name: /Waiting Wren/ }));
    const panel = await screen.findByRole('region', { name: 'Plan Waiting Wren' });
    expect(search().call).toBe('w');
    expect(await within(panel).findByText('Berth B, 1 Mar 16:45')).toBeVisible();
    await user.click(within(panel).getByRole('button', { name: 'Accept suggestion' }));

    expect(api.writes()).toEqual([
      { method: 'PUT', path: '/api/calls/w/plan', body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 } },
    ]);
  });

  it('opens the same state from a link and says when no slot fits', async () => {
    fakeApi({ board: harbour([waiting]) }, (sent) => (sent.path.endsWith('/suggestion') ? { body: { slot: null } } : undefined));
    open('/?call=w');

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('sends nothing for a time in the wrong format', async () => {
    const api = fakeApi({ board: harbour([waiting]) });
    const { user } = open('/?call=w');

    await user.type(await screen.findByLabelText('Arrival (UTC)'), '1 March 16:45');
    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    expect(screen.getByText('Use the format 2027-03-01 16:45')).toBeVisible();
    expect(api.writes()).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    fakeApi({ board: harbour([waiting]) }, (sent) =>
      sent.method === 'PUT' ? { status: 422, body: { violations: ['channel.depth', 'berth.power'] } } : undefined,
    );
    const { user } = open('/?call=w');

    await user.selectOptions(await screen.findByLabelText('Berth'), 'B');
    await user.type(screen.getByLabelText('Arrival (UTC)'), '2027-03-01 12:45');
    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth has no shore power.');
    expect(screen.getByLabelText('Berth')).toHaveValue('B');
    expect(screen.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 12:45');
  });

  it('loads the new state after a conflict, so that saving again works', async () => {
    const state = { board: harbour([waiting]) };
    const api = fakeApi(state, (sent) => {
      if (sent.method !== 'PUT') {
        return undefined;
      }
      state.board = harbour([{ ...waiting, revision: 2 }]);
      return { status: 409, body: {} };
    });
    const { user } = open('/?call=w');
    await user.type(await screen.findByLabelText('Arrival (UTC)'), '2027-03-01 16:45');

    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    await waitFor(() => {
      expect(api.writes().map((sent) => (sent.body as { expectedRevision: number }).expectedRevision)).toEqual([1, 2]);
    });
  });
});

describe('planning the day', () => {
  const stay = { callId: 'w', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 };
  const tooBig = call({ id: 'x', vesselName: 'Too Big', status: 'NeedsReplan' });
  const proposal = { body: { stays: [stay], leftOut: ['x'], cost: 4845 } };

  async function propose(onSave: () => { status?: number; body: unknown }) {
    const api = fakeApi({ board: harbour([waiting, tooBig]) }, (sent) => {
      if (sent.path !== '/api/day-plan') {
        return undefined;
      }
      return sent.method === 'GET' ? proposal : onSave();
    });
    const { user } = open();
    await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
    const region = await screen.findByRole('region', { name: 'Day plan' });
    return { api, user, region };
  }

  it('previews the proposal and saves all of it when accepted', async () => {
    const { api, user, region } = await propose(() => ({ body: { calls: [] } }));

    expect(within(region).getByRole('list', { name: 'Proposed stays' })).toHaveTextContent('Waiting Wren, berth B, 1 Mar 16:45');
    expect(within(region).getByRole('list', { name: 'Left out' })).toHaveTextContent('Too Big');
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByRole('img', { name: 'Proposed: Waiting Wren, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(within(chart).queryByRole('button', { name: /Waiting Wren/ })).not.toBeInTheDocument();
    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
    expect(api.writes()).toEqual([{ method: 'PUT', path: '/api/day-plan', body: { stays: [stay] } }]);
  });

  it('sends nothing when discarded', async () => {
    const { api, user, region } = await propose(() => ({ body: { calls: [] } }));

    await user.click(within(region).getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(api.writes()).toEqual([]);
  });

  it('asks to plan again when the harbour changed', async () => {
    const { user, region } = await propose(() => ({ status: 409, body: {} }));

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

  it('keeps the proposal when saving fails for another reason', async () => {
    const { user, region } = await propose(() => ({ status: 500, body: {} }));

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeVisible();
  });
});
