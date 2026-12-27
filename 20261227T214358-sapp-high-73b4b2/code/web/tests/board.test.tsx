import { cleanup, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { answer, call, fakeHarbour, planned, refusal } from './fakeHarbour';
import { chart, list, renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('the board', () => {
  it('opens at midnight before the earliest ship that waits and shows the harbour', async () => {
    const harbour = fakeHarbour([call({ id: 'w', vesselName: 'Tern', priority: 3 }), planned('p', 'Gannet', 'A', '2027-03-01T16:45:00Z')]);

    renderBoard();

    expect(screen.queryByRole('region', { name: 'Harbour chart' })).not.toBeInTheDocument();
    const view = await chart();
    expect(screen.getByRole('heading', { level: 1, name: 'Slack Water' })).toBeInTheDocument();
    expect(view.getByRole('button', { name: 'Gannet, berth A, 1 Mar 16:45' })).toBeInTheDocument();
    expect(view.getByText('Dredging')).toBeInTheDocument();
    expect(view.getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
    expect((await list('Waiting')).getByRole('button', { name: /Tern.*Priority 3/ })).toBeInTheDocument();
    expect((await list('Needs a new plan')).getByText('Nothing here')).toBeInTheDocument();
    expect(harbour.requests.at(-1)?.url.searchParams.get('from')).toBe('2027-03-01T00:00:00.000Z');
  });

  it('moves the period by a day, keeping it in the URL', async () => {
    const harbour = fakeHarbour([]);
    const { user, search } = renderBoard('/?from=2027-03-01T00:00:00Z');
    await chart();

    await user.click(screen.getByRole('button', { name: 'Later' }));

    expect(search().get('from')).toBe('2027-03-02T00:00:00.000Z');
    await waitFor(() => {
      expect(harbour.requests.at(-1)?.url.searchParams.get('to')).toBe('2027-03-04T00:00:00.000Z');
    });
  });

  it('says when the harbour cannot be loaded and tries again', async () => {
    const harbour = fakeHarbour([]);
    harbour.board = refusal(500);
    const { user } = renderBoard('/?from=2027-03-01T00:00:00Z');
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    harbour.board = undefined;
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    await chart();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('has nothing to plan when no ship waits', async () => {
    fakeHarbour([planned('p', 'Gannet', 'A', '2027-03-01T16:45:00Z')]);

    renderBoard('/?from=2027-03-01T00:00:00Z');

    expect(await screen.findByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});

describe('planning one call', () => {
  const tern = () => call({ id: 'w', vesselName: 'Tern' });
  const open = async (url = '/') => {
    const board = renderBoard(url);
    await board.user.click((await list('Waiting')).getByRole('button', { name: /Tern/ }));
    return board;
  };

  it('puts the call in the URL and accepts the suggestion', async () => {
    const harbour = fakeHarbour([tern()]);
    const { user, search } = await open();
    expect(search().get('call')).toBe('w');
    expect(await screen.findByText('Berth B, 1 Mar 16:45')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));

    expect((await chart()).getByRole('button', { name: 'Tern, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(harbour.saves()[0]?.body).toEqual({ berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 });
  });

  it('opens from a link and says when no slot fits', async () => {
    const harbour = fakeHarbour([tern()]);
    harbour.slot = null;

    renderBoard('/?call=w');

    expect(await screen.findByRole('region', { name: 'Plan Tern' })).toBeInTheDocument();
    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('sends nothing while the arrival has the wrong format', async () => {
    const harbour = fakeHarbour([tern()]);
    const { user } = await open();
    const arrival = screen.getByRole('textbox', { name: 'Arrival (UTC)' });
    await user.clear(arrival);
    await user.type(arrival, '2027-02-30 10:00');

    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    expect(screen.getByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
    expect(harbour.saves()).toHaveLength(0);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const harbour = fakeHarbour([tern()]);
    harbour.onPlan = () => refusal(422, ['channel.depth', 'berth.occupied']);
    const { user } = await open();
    await user.selectOptions(screen.getByRole('combobox', { name: 'Berth' }), 'B');
    const arrival = screen.getByRole('textbox', { name: 'Arrival (UTC)' });
    await user.clear(arrival);
    await user.type(arrival, '2027-03-01 10:00');

    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(arrival).toHaveValue('2027-03-01 10:00');
    expect(screen.getByRole('combobox', { name: 'Berth' })).toHaveValue('B');
  });

  it('shows the new state after someone else changed the call, so that saving works', async () => {
    const harbour = fakeHarbour([tern()]);
    harbour.onPlan = () => {
      harbour.calls = [{ ...tern(), revision: 4 }];
      harbour.onPlan = undefined;
      return refusal(409);
    };
    const { user } = await open();
    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');

    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    await waitFor(() => {
      expect(harbour.saves()[1]?.body).toMatchObject({ expectedRevision: 4 });
    });
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('keeps the entered values when saving fails for another reason', async () => {
    const harbour = fakeHarbour([tern()]);
    harbour.onPlan = () => refusal(500);
    const { user } = await open();

    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(screen.getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 06:00');
  });
});

describe('planning the day', () => {
  const waiting = [call({ id: 'a', vesselName: 'Tern' }), call({ id: 'b', vesselName: 'Gannet' }), call({ id: 'c', vesselName: 'Skua' })];
  const proposal = {
    stays: [
      { callId: 'a', berth: 'A', arrival: '2027-03-01T18:00:00Z', expectedRevision: 1 },
      { callId: 'b', berth: 'B', arrival: '2027-03-01T06:00:00Z', expectedRevision: 1 },
    ],
    leftOut: ['c'],
    cost: 5040,
  };
  const propose = async () => {
    const harbour = fakeHarbour(waiting);
    harbour.dayPlan = proposal;
    const board = renderBoard();
    await chart();
    await board.user.click(screen.getByRole('button', { name: 'Plan the day' }));
    await screen.findByRole('region', { name: 'Day plan' });
    return { ...board, harbour };
  };
  const dayPlan = () => screen.queryByRole('region', { name: 'Day plan' });

  it('previews the stays in order of arrival, also in the chart but not as buttons', async () => {
    await propose();

    const stays = (await list('Proposed stays')).getAllByRole('listitem').map((item) => item.textContent);
    expect(stays).toEqual(['Gannet, berth B, 1 Mar 06:00', 'Tern, berth A, 1 Mar 18:00']);
    expect((await list('Left out')).getByText('Skua')).toBeInTheDocument();
    const view = await chart();
    expect(view.getByText('Gannet')).toBeInTheDocument();
    expect(view.queryByRole('button', { name: /Gannet/ })).not.toBeInTheDocument();
  });

  it('saves the whole proposal and closes it', async () => {
    const { user, harbour } = await propose();

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    await waitFor(() => {
      expect(dayPlan()).not.toBeInTheDocument();
    });
    expect(harbour.saves()[0]?.body).toEqual({ stays: [proposal.stays[1], proposal.stays[0]] });
  });

  it('sends nothing when the proposal is discarded', async () => {
    const { user, harbour } = await propose();

    await user.click(screen.getByRole('button', { name: 'Discard' }));

    expect(dayPlan()).not.toBeInTheDocument();
    expect(harbour.saves()).toHaveLength(0);
  });

  it.each([409, 422])('closes the proposal when the harbour answers %i', async (status) => {
    const { user, harbour } = await propose();
    harbour.onSave = () => refusal(status);

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(dayPlan()).not.toBeInTheDocument();
  });

  it('keeps the proposal when saving fails for another reason', async () => {
    const { user, harbour } = await propose();
    harbour.onSave = () => refusal(500);

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(dayPlan()).toBeInTheDocument();
  });

  it('cannot accept a plan without stays', async () => {
    const harbour = fakeHarbour(waiting);
    harbour.onDayPlan = () => answer({ stays: [], leftOut: ['a', 'b', 'c'], cost: 12960 });
    const { user } = renderBoard();
    await chart();

    await user.click(screen.getByRole('button', { name: 'Plan the day' }));

    expect(await screen.findByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });
});
