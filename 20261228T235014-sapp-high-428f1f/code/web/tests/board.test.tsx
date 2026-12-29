import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { aCall, borealis, FakeHarbour, openBoard } from './harbour';

const chart = () => screen.findByRole('region', { name: 'Harbour chart' });

describe('the board', () => {
  it('opens on the first midnight before the earliest open call', async () => {
    const harbour = new FakeHarbour(
      aCall({ requestedArrival: '2027-03-05T10:00:00Z' }),
      aCall({ id: 'other', requestedArrival: '2027-03-01T23:00:00Z' }),
    );
    openBoard(harbour);

    expect(await screen.findByText('1 Mar 00:00 to 3 Mar 00:00')).toBeVisible();
    expect(harbour.sent.at(-1)?.path).toBe('/api/board?from=2027-03-01T00%3A00%3A00.000Z&to=2027-03-03T00%3A00%3A00.000Z');
  });

  it('stays on its day when the calls change, and moves by 24 hours', async () => {
    const user = userEvent.setup();
    const harbour = new FakeHarbour(aCall());
    const router = openBoard(harbour);
    await chart();

    harbour.board = { ...harbour.board, calls: [] };
    await user.click(screen.getByRole('button', { name: 'Later' }));

    expect(await screen.findByText('2 Mar 00:00 to 4 Mar 00:00')).toBeVisible();
    expect(router.state.location.search.from).toBe('2027-03-02T00:00:00.000Z');
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    expect(await screen.findByText('1 Mar 00:00 to 3 Mar 00:00')).toBeVisible();
  });

  it('shows planned stays as buttons, closures with their reason and the tide with the next high water', async () => {
    const harbour = new FakeHarbour(borealis);
    harbour.board.closures = [{ id: 'c1', from: '2027-03-02T07:00:00Z', to: '2027-03-02T09:00:00Z', reason: 'Dredging' }];
    openBoard(harbour, '/?from=2027-03-01T00:00:00Z');

    const region = await chart();
    expect(within(region).getByRole('button', { name: 'Borealis, berth C, 1 Mar 18:30' })).toBeVisible();
    expect(within(region).getByText('Dredging')).toBeVisible();
    expect(within(region).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription(
      'Next high water 4.4 m at 1 Mar 06:30',
    );
  });

  it('lists the calls that wait and the calls to replan', async () => {
    openBoard(new FakeHarbour(aCall()));

    const waiting = await screen.findByRole('list', { name: 'Waiting' });
    expect(within(waiting).getByRole('button', { name: /Aurora.*Priority 3/ })).toBeVisible();
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByText('Nothing here')).toBeVisible();
  });

  it('says that it loads, and offers another try when that fails', async () => {
    const user = userEvent.setup();
    const harbour = new FakeHarbour(aCall());
    harbour.boardStatus = 500;
    openBoard(harbour);

    expect(await screen.findByText('Loading the harbour')).toBeVisible();
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    harbour.boardStatus = 200;
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await chart()).toBeVisible();
    await waitFor(() => {
      expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    });
  });
});
