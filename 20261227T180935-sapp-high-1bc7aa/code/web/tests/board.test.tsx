import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import { aCall, FakeHarbour } from './fakeHarbour';
import { renderBoard } from './renderBoard';

const polaris = aCall({ id: 'polaris', vesselName: 'Polaris', priority: 4 });
const meridian = aCall({
  id: 'meridian',
  vesselName: 'Meridian',
  status: 'Planned',
  plannedBerth: 'A',
  plannedArrival: '2027-03-01T08:00:00Z',
  revision: 2,
});

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
});

describe('loading the board', () => {
  it('says that it loads, then shows the harbour', async () => {
    harbour.board.calls = [polaris, meridian];
    harbour.board.closures = [{ id: 'c1', from: '2027-03-02T10:00:00Z', to: '2027-03-02T12:00:00Z', reason: 'Regatta' }];
    renderBoard();

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    const chart = await screen.findByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByRole('button', { name: 'Meridian, berth A, 1 Mar 08:00' })).toBeInTheDocument();
    expect(within(chart).getByText('Regatta')).toBeInTheDocument();
    expect(within(chart).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
    expect(screen.getByRole('heading', { level: 1, name: 'Slack Water' })).toBeInTheDocument();
    await waitFor(() => {
      expect(screen.queryByRole('status')).not.toBeInTheDocument();
    });
  });

  it('starts at the day of the earliest call without a plan and moves only when the planner moves it', async () => {
    harbour.board.calls = [
      aCall({ id: 'first', vesselName: 'First', requestedArrival: '2027-03-04T09:00:00Z' }),
      aCall({ id: 'polaris', vesselName: 'Polaris', requestedArrival: '2027-03-05T17:00:00Z' }),
    ];
    const { user, search } = renderBoard();
    await screen.findByText('4 Mar 00:00 to 6 Mar 00:00 UTC');

    await user.click(await screen.findByRole('button', { name: /First/ }));
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    await waitFor(() => {
      expect(within(screen.getByRole('list', { name: 'Waiting' })).queryByText('First')).not.toBeInTheDocument();
    });
    expect(screen.getByText('4 Mar 00:00 to 6 Mar 00:00 UTC')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Later' }));
    expect(await screen.findByText('5 Mar 00:00 to 7 Mar 00:00 UTC')).toBeInTheDocument();
    expect(search()).toEqual({ call: 'first', from: '2027-03-05T00:00:00.000Z' });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    expect(await screen.findByText('4 Mar 00:00 to 6 Mar 00:00 UTC')).toBeInTheDocument();
  });

  it('asks for the 48 hours from the link', async () => {
    renderBoard('/?from=2027-03-01T06:00:00Z');
    await screen.findByRole('region', { name: 'Harbour chart' });
    expect(harbour.sent('GET', '/api/board').map(({ query }) => [query.get('from'), query.get('to')])).toEqual([
      ['2027-03-01T06:00:00.000Z', '2027-03-03T06:00:00.000Z'],
    ]);
  });

  it('offers to try again when loading fails', async () => {
    harbour.reject('GET', '/api/board', 500);
    const { user } = renderBoard();
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    harbour.answers.clear();
    await user.click(screen.getByRole('button', { name: 'Try again' }));
    expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('lists calls by what they need and says when there are none', async () => {
    harbour.board.calls = [polaris];
    renderBoard();
    const waiting = await screen.findByRole('list', { name: 'Waiting' });
    expect(within(waiting).getByRole('button', { name: /Polaris.*Priority 4/ })).toBeInTheDocument();
    expect(screen.getByRole('list', { name: 'Needs a new plan' })).toHaveTextContent('Nothing here');
  });
});
