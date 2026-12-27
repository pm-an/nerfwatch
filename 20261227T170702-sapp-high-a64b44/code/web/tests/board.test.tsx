import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FakeHarbour, plannedCall, problem, shipCall } from './fakeHarbour';
import { renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const chart = () => screen.findByRole('region', { name: 'Harbour chart' });

describe('board', () => {
  it('starts at the day of the earliest open call and stays there when that call is planned', async () => {
    const tern = shipCall('Tern', { requestedArrival: '2027-03-01T10:00:00Z' });
    const harbour = new FakeHarbour(shipCall('Eider', { requestedArrival: '2027-03-02T08:00:00Z' }), tern);
    const { user } = renderBoard(`/?call=${tern.id}`);

    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));

    await screen.findByRole('button', { name: 'Tern, berth B, 1 Mar 16:45' });
    const lastBoard = harbour.requests.findLast(({ path }) => path === '/api/board');
    expect(lastBoard?.search.get('from')).toBe('2027-03-01T00:00:00.000Z');
  });

  it('starts today when no call is open', async () => {
    const harbour = new FakeHarbour(plannedCall('Tern', 'A', '2027-03-01T08:00:00Z'));
    renderBoard();

    await chart();

    const today = `${new Date().toISOString().slice(0, 10)}T00:00:00.000Z`;
    expect(new Set(harbour.requests.map(({ search }) => search.get('from')))).toEqual(new Set([today]));
  });

  it('moves the period by a day and keeps it in the address', async () => {
    new FakeHarbour(shipCall('Tern'));
    const { user, search } = renderBoard('/?from=2027-03-01T00:00:00Z');
    await chart();

    await user.click(screen.getByRole('button', { name: 'Later' }));
    await waitFor(() => {
      expect(search()).toEqual({ from: '2027-03-02T00:00:00.000Z' });
    });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));

    await waitFor(() => {
      expect(search()).toEqual({ from: '2027-03-01T00:00:00.000Z' });
    });
    expect(await screen.findByText('1 Mar 00:00 to 3 Mar 00:00 UTC')).toBeVisible();
  });

  it('draws stays in view, also those that begin before it, and the reasons of closures', async () => {
    const harbour = new FakeHarbour(
      plannedCall('Tern', 'A', '2027-03-01T08:00:00Z'),
      plannedCall('Wilhelmina van Oranje-Nassau II', 'B', '2027-02-28T20:00:00Z', { stayMinutes: 600 }),
      plannedCall('Far Away', 'B', '2027-03-09T20:00:00Z'),
    );
    harbour.board.closures.push({ id: 'c1', from: '2027-03-01T20:00:00Z', to: '2027-03-01T22:00:00Z', reason: 'Dredging' });
    renderBoard('/?from=2027-03-01T00:00:00Z');

    const region = within(await chart());

    expect(region.getAllByRole('button').map((bar) => bar.getAttribute('aria-label'))).toEqual([
      'Tern, berth A, 1 Mar 08:00',
      'Wilhelmina van Oranje-Nassau II, berth B, 28 Feb 20:00',
    ]);
    expect(region.getByText('Wilhelmina van Oranje-Nassau II')).toBeVisible();
    expect(region.getByText('Dredging')).toBeVisible();
  });

  it('describes the tide with the next high water', async () => {
    new FakeHarbour(shipCall('Tern'));
    renderBoard('/?from=2027-03-01T07:00:00Z');

    const tide = await screen.findByRole('img', { name: 'Tide height' });

    expect(tide).toHaveAccessibleDescription('Next high water 4.2 m at 1 Mar 18:55');
  });

  it('lists open calls by what they need and says when a list is empty', async () => {
    new FakeHarbour(shipCall('Eider', { priority: 5 }), plannedCall('Tern', 'A', '2027-03-01T08:00:00Z'));
    renderBoard();

    const waiting = within(await screen.findByRole('list', { name: 'Waiting' }));

    expect(waiting.getAllByRole('button')).toHaveLength(1);
    expect(waiting.getByRole('button', { name: /Eider.*Priority 5/ })).toBeVisible();
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByText('Nothing here')).toBeVisible();
  });

  it('says that it is loading, and offers another try when that fails', async () => {
    const harbour = new FakeHarbour(shipCall('Tern'));
    let fail: (answer: Response) => void = () => undefined;
    harbour.instead.set(
      'GET /api/board',
      () =>
        new Promise((resolve) => {
          fail = resolve;
        }),
    );
    const { user } = renderBoard();

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    fail(problem(500));
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    harbour.instead.clear();
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await chart()).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
