import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, expect, it } from 'vitest';
import { FakeHarbour, makeBoard, makeCall } from '../../tests/harbour';
import { openBoard } from '../../tests/renderBoard';

const PLAN = 'PUT /api/calls/aurora/plan';
let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
});

async function openPlan() {
  const board = openBoard('/?call=aurora');
  return { ...board, region: await screen.findByRole('region', { name: 'Plan Aurora' }) };
}

async function enterPlan(user: ReturnType<typeof openBoard>['user'], arrival = '2027-03-01 17:00') {
  await user.selectOptions(screen.getByLabelText('Berth'), 'A');
  await user.type(screen.getByLabelText('Arrival (UTC)'), arrival);
  await user.click(screen.getByRole('button', { name: 'Save plan' }));
}

it('puts the chosen call in the address and shows when it can move and where it fits', async () => {
  const { user, search } = openBoard();
  await user.click(await screen.findByRole('button', { name: /Aurora/ }));

  const region = await screen.findByRole('region', { name: 'Plan Aurora' });
  expect(search().call).toBe('aurora');
  expect(await within(region).findByText('Berth B, 1 Mar 16:45')).toBeVisible();
  // The channel needs 2.4 m of tide for this ship.
  const windows = within(region).getByRole('list', { name: 'Enough water to move' });
  expect(windows).toHaveTextContent('1 Mar 03:20 to 1 Mar 09:50');
  const chart = screen.getByRole('region', { name: 'Harbour chart' });
  expect(within(chart).getByText('Aurora')).toBeVisible();
  expect(within(chart).queryByRole('button', { name: /Aurora/ })).not.toBeInTheDocument();
});

it('accepts the suggestion and shows the new stay', async () => {
  const { user } = await openPlan();
  await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));

  expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
  const body = { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 };
  expect(harbour.sent('PUT')).toMatchObject([{ body }]);
});

it('has nothing to accept without a slot', async () => {
  harbour.slot = null;
  const { region } = await openPlan();

  expect(await within(region).findByText('No slot fits in the next 48 hours')).toBeVisible();
  expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
});

it.each(['tomorrow', '2027-02-30 10:00', '2027-03-01 24:30'])('refuses %s as an arrival and sends nothing', async (arrival) => {
  const { user } = await openPlan();
  await enterPlan(user, arrival);

  expect(screen.getByLabelText('Arrival (UTC)')).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
  expect(harbour.sent('PUT')).toHaveLength(0);
});

it('names every broken rule and keeps what was entered', async () => {
  harbour.next.set(PLAN, { status: 422, body: { violations: ['berth.length', 'channel.busy'] } });
  const { user } = await openPlan();
  await enterPlan(user);

  const alert = await screen.findByRole('alert');
  expect(alert).toHaveTextContent('The berth is too short for this ship.');
  expect(alert).toHaveTextContent('Another ship uses the channel at that time.');
  expect(screen.getByLabelText('Berth')).toHaveValue('A');
  expect(screen.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 17:00');
});

it('loads the new state after a conflict, so that saving again works', async () => {
  const { user } = await openPlan();
  harbour.next.set(PLAN, { status: 409 });
  harbour.board = makeBoard({ calls: [makeCall({ revision: 4 })] });
  await enterPlan(user);

  expect(await screen.findByText('Someone else changed this call. The latest state is shown.')).toBeVisible();
  await waitFor(() => {
    expect(screen.getByRole('button', { name: 'Save plan' })).toBeEnabled();
  });
  await user.click(screen.getByRole('button', { name: 'Save plan' }));

  expect(await screen.findByRole('button', { name: 'Aurora, berth A, 1 Mar 17:00' })).toBeVisible();
  expect(harbour.sent('PUT').at(-1)?.body).toMatchObject({ expectedRevision: 4 });
});

it('keeps telling about the conflict when the call left the board', async () => {
  const { user } = await openPlan();
  harbour.next.set(PLAN, { status: 409 });
  harbour.board = makeBoard({ calls: [] });
  await enterPlan(user);

  expect(await screen.findByText(/This ship is not on the board/)).toBeVisible();
  expect(screen.getByRole('alert')).toHaveTextContent('Someone else changed this call.');
});

it('offers another try after any other failure', async () => {
  harbour.next.set(PLAN, { status: 500 });
  const { user } = await openPlan();
  await enterPlan(user);

  expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
  expect(screen.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 17:00');
});

it('sends one save, however often the buttons are pressed', async () => {
  const release = harbour.hold(PLAN);
  const { user } = await openPlan();
  await user.dblClick(await screen.findByRole('button', { name: 'Accept suggestion' }));

  expect(screen.getByRole('button', { name: 'Save plan' })).toBeDisabled();
  expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  expect(harbour.sent('PUT')).toHaveLength(1);
  release({ status: 500 });
  await screen.findByRole('alert');
});
