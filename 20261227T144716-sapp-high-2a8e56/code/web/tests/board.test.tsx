import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { FakeHarbour, makeCall } from './fakeHarbour';
import { openBoard } from './openBoard';

const address = '/?from=2027-03-01T00:00:00Z';
const planned = makeCall('p', 'Borealis', { status: 'Planned', plannedBerth: 'A', plannedArrival: '2027-03-01T06:00:00Z' });

function readAddress(name: string): string | null {
  return new URLSearchParams(window.location.search).get(name);
}

describe('board', () => {
  it('starts at the midnight before the earliest request of the calls to plan', async () => {
    const harbour = new FakeHarbour([
      makeCall('a', 'Aurora', { requestedArrival: '2027-03-02T10:00:00Z' }),
      makeCall('b', 'Fram', { requestedArrival: '2027-03-01T23:59:00Z', status: 'NeedsReplan' }),
      { ...planned, requestedArrival: '2027-02-01T00:00:00Z' },
    ]);
    openBoard();

    await screen.findByRole('region', { name: 'Harbour chart' });

    const period = harbour.requests.at(-1)?.query;
    expect(period?.get('from')).toBe('2027-03-01T00:00:00Z');
    expect(period?.get('to')).toBe('2027-03-03T00:00:00Z');
  });

  it('starts today when no call waits', async () => {
    const harbour = new FakeHarbour([planned]);
    openBoard();

    await screen.findByRole('region', { name: 'Harbour chart' });

    expect(harbour.requests.at(-1)?.query.get('from')).toBe(`${new Date().toISOString().slice(0, 10)}T00:00:00Z`);
  });

  it('moves by a day and keeps the period in the address', async () => {
    const harbour = new FakeHarbour([makeCall('a', 'Aurora')]);
    const user = openBoard(`${address}&call=a`);
    await screen.findByRole('region', { name: 'Harbour chart' });

    await user.click(screen.getByRole('button', { name: 'Later' }));

    await waitFor(() => {
      expect(readAddress('from')).toBe('2027-03-02T00:00:00Z');
    });
    expect(readAddress('call')).toBe('a');
    await waitFor(() => {
      expect(harbour.requests.some((request) => request.query.get('from') === '2027-03-02T00:00:00Z')).toBe(true);
    });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    await waitFor(() => {
      expect(readAddress('from')).toBe('2027-03-01T00:00:00Z');
    });
  });

  it('shows stays, closures and the tide in the chart', async () => {
    const harbour = new FakeHarbour([planned]);
    harbour.board.closures = [{ id: 'c', from: '2027-03-01T08:00:00Z', to: '2027-03-01T09:00:00Z', reason: 'Dredging' }];
    openBoard(address);

    const chart = await screen.findByRole('region', { name: 'Harbour chart' });

    expect(within(chart).getByRole('button', { name: 'Borealis, berth A, 1 Mar 06:00' })).toHaveTextContent('Borealis');
    expect(within(chart).getByText(/Dredging/)).toBeInTheDocument();
    expect(within(chart).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  });

  it('lists the calls to plan with their priority', async () => {
    new FakeHarbour([makeCall('a', 'Aurora', { priority: 4 }), planned]);
    openBoard(address);

    const waiting = await screen.findByRole('list', { name: 'Waiting' });

    expect(within(waiting).getAllByRole('button')).toHaveLength(1);
    expect(within(waiting).getByRole('button', { name: /Aurora.*Priority 4/ })).toBeEnabled();
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByText('Nothing here')).toBeInTheDocument();
  });

  it('offers another try after a failure', async () => {
    const harbour = new FakeHarbour([makeCall('a', 'Aurora')]);
    harbour.refuseOnce('GET /api/board', 500);
    const user = openBoard();
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('says that it is loading', async () => {
    const harbour = new FakeHarbour();
    harbour.holdOnce('GET /api/board');
    openBoard();

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
  });

  it('keeps the lists while another period loads', async () => {
    const harbour = new FakeHarbour([makeCall('a', 'Aurora')]);
    const user = openBoard(address);
    await screen.findByRole('region', { name: 'Harbour chart' });
    harbour.holdOnce('GET /api/board');

    await user.click(screen.getByRole('button', { name: 'Later' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    expect(screen.getByRole('button', { name: /Aurora/ })).toBeInTheDocument();
  });
});
