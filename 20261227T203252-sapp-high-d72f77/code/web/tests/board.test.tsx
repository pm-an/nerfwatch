import { cleanup, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, fakeHarbour, tern } from './fakeHarbour';
import { renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('the board', () => {
  it('shows stays, closures, the tide and the calls that wait', async () => {
    fakeHarbour([tern, call()]);
    renderBoard();

    const chart = await screen.findByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByRole('button', { name: 'Tern, berth A, 1 Mar 06:00' })).toBeInTheDocument();
    expect(within(chart).getByText('Dredging')).toBeInTheDocument();
    expect(within(chart).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
    expect(within(screen.getByRole('list', { name: 'Waiting' })).getByRole('button')).toHaveAccessibleName(/Skua.*Priority 3/);
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByText('Nothing here')).toBeInTheDocument();
  });

  it('opens at the day of the earliest call that needs a slot, and moves a day at a time', async () => {
    fakeHarbour([call({ requestedArrival: '2027-03-02T15:00:00Z' })]);
    const { user, history } = renderBoard('/');

    await screen.findByRole('region', { name: 'Harbour chart' });
    expect(new URLSearchParams(history.location.search).get('from')).toBe('2027-03-02T00:00:00.000Z');
    await user.click(screen.getByRole('button', { name: 'Later' }));
    expect(new URLSearchParams(history.location.search).get('from')).toBe('2027-03-03T00:00:00.000Z');
  });

  it('says that loading failed and tries again', async () => {
    const harbour = fakeHarbour([call()]);
    harbour.board = { status: 500 };
    const { user } = renderBoard();

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    harbour.board = undefined;
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeInTheDocument();
  });
});

describe('planning one call', () => {
  const choose = async (address?: string) => {
    const page = renderBoard(address);
    await page.user.click(await screen.findByRole('button', { name: /Skua.*Priority/ }));
    return { ...page, panel: await screen.findByRole('region', { name: 'Plan Skua' }) };
  };

  it('keeps the choice in the address and accepts the suggestion', async () => {
    const harbour = fakeHarbour([call()]);
    const { user, history, panel } = await choose();

    expect(history.location.search).toContain('call=skua');
    expect(await within(panel).findByText('Berth B, 1 Mar 07:00')).toBeInTheDocument();
    await user.click(within(panel).getByRole('button', { name: 'Accept suggestion' }));

    expect(harbour.sent.find((request) => request.method === 'PUT')).toEqual({
      method: 'PUT',
      path: '/api/calls/skua/plan',
      body: { berth: 'B', arrival: '2027-03-01T07:00:00Z', expectedRevision: 1 },
    });
  });

  it('opens the same state from a link', async () => {
    fakeHarbour([call()]);
    renderBoard('/?from=2027-03-01T00:00:00Z&call=skua');

    expect(await screen.findByRole('region', { name: 'Plan Skua' })).toBeInTheDocument();
  });

  it('sends nothing when the time has the wrong form', async () => {
    const harbour = fakeHarbour([call()]);
    const { user, panel } = await choose();

    await user.type(within(panel).getByLabelText('Arrival (UTC)'), '2027-02-30 10:00');
    await user.click(within(panel).getByRole('button', { name: 'Save plan' }));

    expect(within(panel).getByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
    expect(harbour.sent.filter((request) => request.method === 'PUT')).toHaveLength(0);
  });

  const save = async (status: number, body: unknown) => {
    const harbour = fakeHarbour([call()]);
    harbour.plan = () => {
      // By the time of the answer someone else has changed the call.
      harbour.calls = [call({ revision: 5 })];
      return { status, body };
    };
    const page = await choose();
    await page.user.selectOptions(within(page.panel).getByLabelText('Berth'), 'B');
    await page.user.type(within(page.panel).getByLabelText('Arrival (UTC)'), '2027-03-01 16:45');
    await page.user.click(within(page.panel).getByRole('button', { name: 'Save plan' }));
    return { ...page, harbour };
  };

  it('names every broken rule and keeps what was entered', async () => {
    const { panel } = await save(422, { violations: ['channel.depth', 'berth.occupied'] });

    const alert = await within(panel).findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(within(panel).getByLabelText('Berth')).toHaveValue('B');
    expect(within(panel).getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 16:45');
  });

  it('loads the new state after a conflict, so that saving again works', async () => {
    const { user, harbour, panel } = await save(409, {});

    expect(await within(panel).findByRole('alert')).toHaveTextContent('Someone else changed this call.');
    await vi.waitFor(() => {
      expect(within(panel).getByRole('button', { name: 'Save plan' })).toBeEnabled();
    });
    await user.click(within(panel).getByRole('button', { name: 'Save plan' }));

    const revisions = harbour.sent.filter((request) => request.method === 'PUT').map((request) => request.body);
    expect(revisions).toMatchObject([{ expectedRevision: 1 }, { expectedRevision: 5 }]);
  });

  it('says so when saving fails for another reason', async () => {
    const { panel } = await save(500, {});

    expect(await within(panel).findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(within(panel).getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 16:45');
  });
});

describe('the day plan', () => {
  const propose = async (harbour: ReturnType<typeof fakeHarbour>) => {
    const page = renderBoard();
    await screen.findByRole('region', { name: 'Harbour chart' });
    await page.user.click(screen.getByRole('button', { name: 'Plan the day' }));
    return { ...page, harbour, region: await screen.findByRole('region', { name: 'Day plan' }) };
  };

  it('shows the proposal by name, draws it without buttons, and saves it whole', async () => {
    const harbour = fakeHarbour([call(), call({ id: 'gull', vesselName: 'Gull' })]);
    harbour.dayPlan = {
      body: {
        stays: [
          { callId: 'skua', berth: 'B', arrival: '2027-03-01T09:00:00Z', expectedRevision: 1 },
          { callId: 'gull', berth: 'A', arrival: '2027-03-01T07:00:00Z', expectedRevision: 1 },
        ],
        leftOut: [],
        cost: 0,
      },
    };
    const { user, region } = await propose(harbour);

    const entries = within(within(region).getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(entries.map((entry) => entry.textContent)).toEqual(['Gull, berth A, 1 Mar 07:00', 'Skua, berth B, 1 Mar 09:00']);
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Skua')).toBeInTheDocument();
    expect(within(chart).queryByRole('button')).not.toBeInTheDocument();
    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(harbour.sent.find((request) => request.method === 'PUT')?.body).toMatchObject({
      stays: [{ callId: 'gull' }, { callId: 'skua', berth: 'B', arrival: '2027-03-01T09:00:00Z', expectedRevision: 1 }],
    });
    await vi.waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
  });

  it('lists who is left out, offers nothing to accept, and can be discarded', async () => {
    const harbour = fakeHarbour([call()]);
    harbour.dayPlan = { body: { stays: [], leftOut: ['skua'], cost: 12_960 } };
    const { user, region } = await propose(harbour);

    expect(within(within(region).getByRole('list', { name: 'Left out' })).getByText('Skua')).toBeInTheDocument();
    expect(within(region).getByRole('button', { name: 'Accept plan' })).toBeDisabled();
    await user.click(within(region).getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(harbour.sent.filter((request) => request.method === 'PUT')).toHaveLength(0);
  });

  it('closes the proposal when the harbour changed', async () => {
    const harbour = fakeHarbour([call()]);
    harbour.save = () => ({ status: 409 });
    const { user, region } = await propose(harbour);

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

  it('keeps the proposal when saving it fails otherwise', async () => {
    const harbour = fakeHarbour([call()]);
    harbour.save = () => ({ status: 500 });
    const { user, region } = await propose(harbour);

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeInTheDocument();
  });

  it('has nothing to plan when both lists are empty', async () => {
    fakeHarbour([tern]);
    renderBoard();
    await screen.findByRole('region', { name: 'Harbour chart' });

    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});
