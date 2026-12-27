import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { FakeHarbour, later, makeBoard, makeCall, makePlanned, openBoard } from './fakeHarbour';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
});

describe('the period', () => {
  it('starts on the day of the first call that needs a place', async () => {
    harbour.board = makeBoard([
      makeCall({ id: 'late', vesselName: 'Late', requestedArrival: '2027-03-04T10:00:00Z' }),
      makeCall({ id: 'lost', vesselName: 'Lost', status: 'NeedsReplan', requestedArrival: '2027-03-02T23:00:00Z' }),
      makePlanned('Settled', 'A', '2027-03-01T10:00:00Z', { requestedArrival: '2027-03-01T10:00:00Z' }),
    ]);
    openBoard();

    expect(await screen.findByText('2 Mar 00:00 to 4 Mar 00:00 UTC')).toBeInTheDocument();
    expect(harbour.boardPeriods().at(-1)).toBe('2027-03-02T00:00:00.000Z');
  });

  it('stays where it is when the first call gets its place', async () => {
    const other = makeCall({ id: 'late', vesselName: 'Late', requestedArrival: '2027-03-04T10:00:00Z' });
    harbour.board = makeBoard([makeCall(), other]);
    openBoard('/?call=aurora');
    const accept = await screen.findByRole('button', { name: 'Accept suggestion' });
    harbour.board = makeBoard([makePlanned('Aurora', 'B', '2027-03-01T16:45:00Z'), other]);
    await userEvent.click(accept);

    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(screen.getByText('1 Mar 00:00 to 3 Mar 00:00 UTC')).toBeInTheDocument();
  });

  it('comes from the link and moves by a day', async () => {
    const { search } = openBoard('/?from=2027-05-01T06:00:00%2B02:00');
    await screen.findByText('1 May 04:00 to 3 May 04:00 UTC');

    await userEvent.click(screen.getByRole('button', { name: 'Later' }));
    expect(await screen.findByText('2 May 04:00 to 4 May 04:00 UTC')).toBeInTheDocument();
    expect(search().get('from')).toBe('2027-05-02T04:00:00.000Z');

    await userEvent.click(screen.getByRole('button', { name: 'Earlier' }));
    await userEvent.click(screen.getByRole('button', { name: 'Earlier' }));
    expect(await screen.findByText('30 Apr 04:00 to 2 May 04:00 UTC')).toBeInTheDocument();
  });
});

describe('loading the board', () => {
  it('says that it loads', async () => {
    const board = later();
    harbour.answerNext('GET', '/api/board', board.answer);
    openBoard();

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    board.resolve({ status: 200, body: harbour.board });
    expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeInTheDocument();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it.each(['/', '/?from=2027-03-01T00:00:00Z'])('can be tried again after a failure at %s', async (url) => {
    harbour.answerNext('GET', '/api/board', 'offline');
    openBoard(url);

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});

describe('the chart', () => {
  it('has a button for every planned stay in view, the closures and the tide', async () => {
    harbour.board = makeBoard([makeCall(), makePlanned('Borealis', 'A', '2027-03-01T16:45:00Z')]);
    harbour.board.closures = [{ id: 'c', from: '2027-03-01T08:00:00Z', to: '2027-03-01T09:00:00Z', reason: 'Dredging' }];
    openBoard();

    const chart = await screen.findByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByRole('button')).toHaveAccessibleName('Borealis, berth A, 1 Mar 16:45');
    expect(within(chart).getByText('Dredging')).toBeInTheDocument();
    expect(within(chart).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  });

  it('says so when no ship is planned', async () => {
    openBoard();

    expect(await screen.findByText('No ship is planned in these two days.')).toBeInTheDocument();
  });
});

describe('the lists', () => {
  it('hold the waiting calls and the calls that lost their plan', async () => {
    harbour.board = makeBoard([makeCall(), makePlanned('Lost', 'A', '2027-03-01T10:00:00Z', { status: 'NeedsReplan', priority: 5 })]);
    openBoard();

    expect(within(await screen.findByRole('list', { name: 'Waiting' })).getByRole('button')).toHaveAccessibleName(/Aurora.*Priority 3/);
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByRole('button')).toHaveAccessibleName(/Lost.*Priority 5/);
    expect(screen.queryByText('Nothing here')).not.toBeInTheDocument();
  });

  it('say when they are empty', async () => {
    harbour.board = makeBoard([]);
    openBoard();

    expect(await screen.findAllByText('Nothing here')).toHaveLength(2);
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});
