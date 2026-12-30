import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, expect, it } from 'vitest';
import { FakeHarbour, makeBoard, makeCall } from '../../tests/harbour';
import { openBoard } from '../../tests/renderBoard';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
  harbour.board = makeBoard({
    calls: [
      makeCall(),
      makeCall({ id: 'borealis', vesselName: 'Borealis' }),
      makeCall({ id: 'cygnus', vesselName: 'Cygnus' }),
    ],
  });
  harbour.dayPlan = {
    stays: [
      { callId: 'aurora', berth: 'B', arrival: '2027-03-01T18:45:00Z', expectedRevision: 1 },
      { callId: 'borealis', berth: 'A', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
    ],
    leftOut: ['cygnus'],
    cost: 5250,
  };
});

async function askForPlan() {
  const { user } = openBoard();
  await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  return { user, region: await screen.findByRole('region', { name: 'Day plan' }) };
}

it('shows the proposal in order of arrival and draws it without buttons', async () => {
  const { region } = await askForPlan();

  const stays = within(within(region).getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
  expect(stays.map((stay) => stay.textContent)).toEqual(['Borealis, berth A, 1 Mar 16:45', 'Aurora, berth B, 1 Mar 18:45']);
  expect(within(region).getByRole('list', { name: 'Left out' })).toHaveTextContent('Cygnus');
  const chart = screen.getByRole('region', { name: 'Harbour chart' });
  expect(within(chart).getByText('Borealis')).toBeVisible();
  expect(within(chart).queryByRole('button')).not.toBeInTheDocument();
});

it('tells that it is planning until the answer comes', async () => {
  const release = harbour.hold('GET /api/day-plan');
  const { user } = openBoard();
  await user.click(await screen.findByRole('button', { name: 'Plan the day' }));

  expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
  release({ status: 500 });

  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  expect(screen.queryByText('Planning the day')).not.toBeInTheDocument();
});

it('knows the name of a ship that came after the board was loaded', async () => {
  const { user } = openBoard();
  await screen.findByRole('button', { name: /Aurora/ });
  harbour.board = makeBoard({ calls: [makeCall({ id: 'delphi', vesselName: 'Delphi' })] });
  harbour.dayPlan = {
    stays: [{ callId: 'delphi', berth: 'A', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 }],
    leftOut: [],
    cost: 0,
  };
  await user.click(screen.getByRole('button', { name: 'Plan the day' }));

  expect(await screen.findByText('Delphi, berth A, 1 Mar 16:45')).toBeVisible();
});

it('saves the whole proposal and shows the new stays', async () => {
  const { user } = await askForPlan();
  await user.click(screen.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('button', { name: 'Borealis, berth A, 1 Mar 16:45' })).toBeVisible();
  await waitFor(() => {
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });
  const { stays } = harbour.dayPlan;
  expect(harbour.sent('PUT')).toEqual([{ method: 'PUT', path: '/api/day-plan', body: { stays } }]);
});

it('sends nothing when the proposal is discarded', async () => {
  const { user } = await askForPlan();
  await user.click(screen.getByRole('button', { name: 'Discard' }));

  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(harbour.sent('PUT')).toHaveLength(0);
});

it('cannot accept a proposal without stays', async () => {
  harbour.dayPlan = { stays: [], leftOut: ['aurora'], cost: 8640 };
  await askForPlan();

  expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
});

it.each([409, 422])('drops the proposal when the harbour changed (%i)', async (status) => {
  const { user } = await askForPlan();
  harbour.next.set('PUT /api/day-plan', { status });
  harbour.board = makeBoard({ calls: [makeCall({ vesselName: 'Renamed' })] });
  await user.click(screen.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(screen.getByRole('button', { name: /Renamed/ })).toBeVisible();
});

it('keeps the proposal after any other failure', async () => {
  const { user } = await askForPlan();
  harbour.next.set('PUT /api/day-plan', { status: 500 });
  await user.click(screen.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  expect(screen.getByRole('region', { name: 'Day plan' })).toBeVisible();
});
