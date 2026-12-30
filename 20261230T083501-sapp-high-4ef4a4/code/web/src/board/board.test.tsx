import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, expect, it } from 'vitest';
import { FakeHarbour, makeBoard, makeCall } from '../../tests/harbour';
import { openBoard } from '../../tests/renderBoard';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
});

const planned = makeCall({
  id: 'borealis',
  vesselName: 'Borealis',
  status: 'Planned',
  plannedBerth: 'A',
  plannedArrival: '2027-03-01T16:45:00Z',
});

const boardRequests = () =>
  harbour.requests.filter((request) => request.path.startsWith('/api/board')).map((request) => request.path);

it('shows planned stays, closures, the tide and the lists', async () => {
  harbour.board = makeBoard({
    calls: [makeCall(), planned, makeCall({ id: 'cygnus', vesselName: 'Cygnus', status: 'NeedsReplan', priority: 5 })],
    closures: [{ id: 'fog', from: '2027-03-01T12:00:00Z', to: '2027-03-01T14:00:00Z', reason: 'Fog' }],
  });
  openBoard();

  const chart = await screen.findByRole('region', { name: 'Harbour chart' });
  expect(within(chart).getByRole('button', { name: 'Borealis, berth A, 1 Mar 16:45' })).toHaveTextContent('Borealis');
  expect(within(chart).getByText('Fog')).toBeVisible();
  const tide = within(chart).getByRole('img', { name: 'Tide height' });
  expect(tide).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  const waiting = within(screen.getByRole('list', { name: 'Waiting' }));
  expect(waiting.getByRole('button', { name: /Aurora.*Priority 2/ })).toBeVisible();
  const replan = within(screen.getByRole('list', { name: 'Needs a new plan' }));
  expect(replan.getByRole('button', { name: /Cygnus.*Priority 5/ })).toBeVisible();
});

it('says that a list is empty and has no day to plan then', async () => {
  harbour.board = makeBoard({ calls: [planned] });
  openBoard('/?from=2027-03-01T00:00:00Z');

  expect(await screen.findAllByText('Nothing here')).toHaveLength(2);
  expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
});

it('opens at the first day with a call that needs a plan and moves by a day', async () => {
  harbour.board = makeBoard({
    calls: [
      makeCall({ requestedArrival: '2027-03-05T23:00:00Z' }),
      makeCall({ id: 'borealis', requestedArrival: '2027-03-04T01:00:00Z' }),
    ],
  });
  const { user, search } = openBoard();

  await screen.findByRole('region', { name: 'Harbour chart' });
  const period = new URLSearchParams({ from: '2027-03-04T00:00:00.000Z', to: '2027-03-06T00:00:00.000Z' });
  await waitFor(() => {
    expect(boardRequests().at(-1)).toBe(`/api/board?${period.toString()}`);
  });
  await user.click(screen.getByRole('button', { name: 'Later' }));

  await waitFor(() => {
    expect(search().from).toBe('2027-03-05T00:00:00.000Z');
  });
  expect(boardRequests().at(-1)).toContain('from=2027-03-05');
  await user.click(screen.getByRole('button', { name: 'Earlier' }));
  await waitFor(() => {
    expect(search().from).toBe('2027-03-04T00:00:00.000Z');
  });
});

it('keeps the first period when the calls change', async () => {
  const { user } = openBoard();
  await user.click(await screen.findByRole('button', { name: /Aurora/ }));
  const early = makeCall({ id: 'early', vesselName: 'Early', requestedArrival: '2027-02-01T00:00:00Z' });
  harbour.board = makeBoard({ calls: [makeCall(), early] });
  await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));

  await screen.findByRole('button', { name: /Early/ });
  expect(boardRequests().at(-1)).toContain('from=2027-03-01');
});

it('tells that it is loading, and offers another try after a failure', async () => {
  harbour.next.set('GET /api/board', { status: 500 });
  const { user } = openBoard();

  expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
  expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
  await user.click(screen.getByRole('button', { name: 'Try again' }));

  expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeVisible();
  expect(screen.queryByRole('alert')).not.toBeInTheDocument();
});
