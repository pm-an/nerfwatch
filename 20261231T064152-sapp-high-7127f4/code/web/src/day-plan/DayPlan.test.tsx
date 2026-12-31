import { screen, waitFor, within } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import { json, makeCall, makePlannedCall, startFakeApi } from '../../tests/harbour';
import { renderBoard } from '../../tests/renderBoard';

afterEach(() => {
  vi.unstubAllGlobals();
});

const stays = [
  { callId: 'late', berth: 'A', arrival: '2027-03-01T18:00:00Z', expectedRevision: 3 },
  { callId: 'vega', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
];

function startHarbour() {
  const api = startFakeApi([
    makeCall(),
    makeCall({ id: 'late', vesselName: 'Late', revision: 3 }),
    makeCall({ id: 'long', vesselName: 'Long' }),
  ]);
  api.dayPlan = { stays, leftOut: ['long'], cost: 100 };
  return api;
}

async function openProposal() {
  const board = renderBoard('/?from=2027-03-01T00:00:00Z');
  await board.user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  await screen.findByRole('region', { name: 'Day plan' });
  return board;
}

const entriesOf = (list: string) =>
  within(screen.getByRole('list', { name: list }))
    .getAllByRole('listitem')
    .map((item) => item.textContent);

it('lists the proposed stays by arrival and the ships left out', async () => {
  startHarbour();
  await openProposal();

  expect(entriesOf('Proposed stays')).toEqual(['Vega, berth B, 1 Mar 16:45', 'Late, berth A, 1 Mar 18:00']);
  expect(entriesOf('Left out')).toEqual(['Long']);
});

it('draws the proposed stays in the chart, but not as buttons', async () => {
  startHarbour();
  await openProposal();

  const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
  expect(chart.getByText('Late')).toBeVisible();
  expect(chart.queryByRole('button')).not.toBeInTheDocument();
});

it('names a ship that joined after the board was loaded', async () => {
  const api = startHarbour();
  const { user } = renderBoard('/?from=2027-03-01T00:00:00Z');
  const open = await screen.findByRole('button', { name: 'Plan the day' });
  await screen.findByRole('region', { name: 'Harbour chart' });
  api.board.calls = [...api.board.calls, makeCall({ id: 'new', vesselName: 'Newcomer' })];
  api.dayPlan = { stays: [{ callId: 'new', berth: 'A', arrival: '2027-03-01T18:00:00Z', expectedRevision: 1 }], leftOut: [], cost: 0 };
  await user.click(open);

  expect(await screen.findByText('Newcomer, berth A, 1 Mar 18:00')).toBeVisible();
  expect(screen.queryByRole('list', { name: 'Left out' })).not.toBeInTheDocument();
});

it('shows a status until the proposal is there', async () => {
  const api = startHarbour();
  api.onPropose = () => new Promise(() => undefined);
  const { user } = renderBoard('/?from=2027-03-01T00:00:00Z');
  await screen.findByRole('region', { name: 'Harbour chart' });
  await user.click(screen.getByRole('button', { name: 'Plan the day' }));

  expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
});

it('saves the whole proposal, closes and shows the new stays', async () => {
  const api = startHarbour();
  api.onAccept = () => {
    api.board.calls = [makePlannedCall()];
    return json({ calls: api.board.calls });
  };
  const { user } = await openProposal();
  await user.click(screen.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('button', { name: 'Vega, berth B, 1 Mar 16:45' })).toBeVisible();
  await waitFor(() => {
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });
  expect(api.saves().map(({ url, body }) => [url.pathname, body])).toEqual([['/api/day-plan', { stays }]]);
});

it('sends nothing when the proposal is discarded', async () => {
  const api = startHarbour();
  const { user } = await openProposal();
  await user.click(screen.getByRole('button', { name: 'Discard' }));

  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(api.saves()).toEqual([]);
});

it('cannot accept a proposal without stays', async () => {
  const api = startHarbour();
  api.dayPlan = { stays: [], leftOut: ['vega', 'late', 'long'], cost: 1 };
  await openProposal();

  expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
});

it.each([409, 422])('closes and loads the new state when accepting gives %i', async (status) => {
  const api = startHarbour();
  api.onAccept = () => {
    api.board.calls = [makeCall({ vesselName: 'Changed' })];
    return json({}, status);
  };
  const { user } = await openProposal();
  await user.click(screen.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(screen.getByRole('button', { name: /Changed/ })).toBeVisible();
});

it('keeps the proposal after any other failure of accepting it', async () => {
  const api = startHarbour();
  api.onAccept = () => json({}, 500);
  const { user } = await openProposal();
  await user.click(screen.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  expect(entriesOf('Proposed stays')).toHaveLength(2);
});

it('keeps the proposal when a new one fails', async () => {
  const api = startHarbour();
  const { user } = await openProposal();
  api.onPropose = () => json({}, 500);
  await user.click(screen.getByRole('button', { name: 'Plan the day' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  expect(entriesOf('Proposed stays')).toHaveLength(2);
});

it('starts no other save while the day plan is being saved', async () => {
  const api = startHarbour();
  api.onAccept = () => new Promise(() => undefined);
  const { user } = await openProposal();
  await user.click(screen.getByRole('button', { name: /Vega/ }));
  const suggestion = await screen.findByRole('button', { name: 'Accept suggestion' });

  await user.click(screen.getByRole('button', { name: 'Accept plan' }));

  await waitFor(() => {
    expect(suggestion).toBeDisabled();
  });
  expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  expect(screen.getByRole('button', { name: 'Save plan' })).toBeDisabled();
});
