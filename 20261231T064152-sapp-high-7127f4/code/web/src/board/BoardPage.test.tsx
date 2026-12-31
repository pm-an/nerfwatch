import { screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { json, makeCall, makePlannedCall, startFakeApi } from '../../tests/harbour';
import { renderBoard } from '../../tests/renderBoard';

afterEach(() => {
  vi.unstubAllGlobals();
  vi.useRealTimers();
});

const chart = () => screen.findByRole('region', { name: 'Harbour chart' });

describe('the period', () => {
  it('starts at the midnight before the earliest request that has no plan', async () => {
    const api = startFakeApi([
      makePlannedCall({ id: 'early', requestedArrival: '2027-02-01T10:00:00Z' }),
      makeCall({ requestedArrival: '2027-03-02T10:00:00Z' }),
      makeCall({ id: 'other', status: 'NeedsReplan', requestedArrival: '2027-03-01T23:59:00Z' }),
    ]);
    renderBoard();
    await chart();

    const period = api.sent.at(-1)?.url.searchParams;
    expect([period?.get('from'), period?.get('to')]).toEqual(['2027-03-01T00:00:00Z', '2027-03-03T00:00:00Z']);
  });

  it('starts today when nothing waits', async () => {
    vi.useFakeTimers({ now: new Date('2027-05-06T13:00:00Z'), toFake: ['Date'] });
    const api = startFakeApi([]);
    renderBoard();
    await chart();

    expect(api.sent.at(-1)?.url.searchParams.get('from')).toBe('2027-05-06T00:00:00Z');
  });

  it('stays where it was chosen when the waiting calls change, until the planner moves it', async () => {
    const api = startFakeApi();
    const { router, user } = renderBoard();
    await chart();
    api.board.calls = [makeCall({ requestedArrival: '2027-06-01T10:00:00Z' })];

    await user.click(screen.getByRole('button', { name: 'Later' }));
    await waitFor(() => {
      expect(router.state.location.search).toEqual({ from: '2027-03-02T00:00:00Z' });
    });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    await waitFor(() => {
      expect(router.state.location.search).toEqual({ from: '2027-03-01T00:00:00Z' });
    });
  });

  it('comes from the address when that names one', async () => {
    const api = startFakeApi();
    renderBoard('/?from=2027-04-05T06:00:00%2B02:00');
    await chart();

    expect(api.sent.map(({ url }) => url.searchParams.get('from'))).toEqual(['2027-04-05T04:00:00Z']);
  });
});

describe('the chart', () => {
  it('has a button for every planned stay and the reason of every closure', async () => {
    const api = startFakeApi([makePlannedCall()]);
    api.board.closures = [{ id: 'closure', from: '2027-03-01T08:00:00Z', to: '2027-03-01T10:00:00Z', reason: 'Dredging' }];
    renderBoard('/?from=2027-03-01T00:00:00Z');

    const region = within(await chart());
    expect(region.getByRole('button', { name: 'Vega, berth B, 1 Mar 16:45' })).toHaveTextContent('Vega');
    expect(region.getByText('Dredging')).toBeVisible();
  });

  it('describes the tide with the next high water', async () => {
    startFakeApi();
    renderBoard('/?from=2027-03-01T00:00:00Z');

    const tide = within(await chart()).getByRole('img', { name: 'Tide height' });
    expect(tide).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  });
});

describe('the lists', () => {
  it('hold the calls that wait and those that need a new plan', async () => {
    startFakeApi([makeCall(), makePlannedCall({ id: 'hit', vesselName: 'Hit', status: 'NeedsReplan', priority: 5 })]);
    renderBoard();
    await chart();

    expect(within(screen.getByRole('list', { name: 'Waiting' })).getByRole('button')).toHaveAccessibleName(/Vega.*Priority 2/);
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByRole('button')).toHaveAccessibleName(/Hit.*Priority 5/);
  });

  it('say so when they are empty', async () => {
    startFakeApi([]);
    renderBoard();
    await chart();

    expect(within(screen.getByRole('list', { name: 'Waiting' })).getByText('Nothing here')).toBeVisible();
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByText('Nothing here')).toBeVisible();
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});

describe('loading', () => {
  it('shows a status until the harbour is there', async () => {
    const api = startFakeApi();
    let arrive: (answer: Response) => void = () => undefined;
    api.onBoard = () =>
      new Promise((resolve) => {
        arrive = resolve;
      });
    renderBoard('/?from=2027-03-01T00:00:00Z');

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    arrive(json(api.board));
    await chart();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it.each(['/', '/?from=2027-03-01T00:00:00Z'])('tells when it failed at %s and tries again', async (address) => {
    const api = startFakeApi();
    const works = api.onBoard;
    api.onBoard = () => json({}, 500);
    const { user } = renderBoard(address);

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    api.onBoard = works;
    await user.click(screen.getByRole('button', { name: 'Try again' }));
    await chart();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
