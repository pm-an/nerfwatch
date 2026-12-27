import { screen, waitFor, within } from '@testing-library/react';
import { expect, it } from 'vitest';
import { open } from './open';
import { FakeServer, call, heldAnswer, planned } from './server';

const route = 'PUT /api/day-plan';
const stays = [
  { callId: 'borealis', berth: 'A', arrival: '2027-03-01T17:45:00Z', expectedRevision: 3 },
  { callId: 'aurora', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
];

async function openBoard() {
  const server = new FakeServer();
  server.board.calls = [
    call(),
    call({ id: 'borealis', vesselName: 'Borealis', status: 'NeedsReplan', revision: 3 }),
    call({ id: 'corona', vesselName: 'Corona' }),
  ];
  server.dayPlan = { stays, leftOut: ['corona'], cost: 5000 };
  const page = open();
  await screen.findByRole('region', { name: 'Harbour chart' });
  return { server, ...page };
}

async function openProposal() {
  const page = await openBoard();
  await page.user.click(screen.getByRole('button', { name: 'Plan the day' }));
  await screen.findByRole('region', { name: 'Day plan' });
  return page;
}

it('shows the proposal in order of arrival, with the calls left out, and draws it without buttons', async () => {
  await openProposal();

  const entries = within(screen.getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
  expect(entries.map((entry) => entry.textContent)).toEqual(['Aurora, berth B, 1 Mar 16:45', 'Borealis, berth A, 1 Mar 17:45']);
  expect(screen.getByRole('list', { name: 'Left out' })).toHaveTextContent('Corona');
  const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
  expect(chart.getByText('Aurora')).toBeInTheDocument();
  expect(chart.getByText('Borealis')).toBeInTheDocument();
  expect(chart.queryByRole('button')).not.toBeInTheDocument();
});

it('loads the board with the proposal, so that a ship that is new to the board has a name', async () => {
  const { server, user } = await openBoard();
  server.board.calls.push(call({ id: 'new', vesselName: 'Newcomer' }));
  server.dayPlan = { stays: [], leftOut: ['new'], cost: 4320 };

  await user.click(screen.getByRole('button', { name: 'Plan the day' }));

  expect(await screen.findByRole('list', { name: 'Left out' })).toHaveTextContent('Newcomer');
  expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
});

it('says that it is planning until the answer comes', async () => {
  const { server, user } = await openBoard();
  const { answer, finish } = heldAnswer(server.dayPlan);
  server.on('GET /api/day-plan', answer);

  await user.click(screen.getByRole('button', { name: 'Plan the day' }));
  expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
  finish();

  await screen.findByRole('region', { name: 'Day plan' });
  expect(screen.queryByRole('status')).not.toBeInTheDocument();
});

it('accepts the whole proposal once and shows the new stays', async () => {
  const { server, user } = await openProposal();
  server.on(route, () => {
    server.board.calls = [planned(), planned({ id: 'borealis', vesselName: 'Borealis', plannedBerth: 'A' })];
    return { status: 200, body: { calls: [] } };
  });

  await user.dblClick(screen.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeInTheDocument();
  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(server.sent(route).map((request) => request.body)).toEqual([{ stays }]);
});

it('discards the proposal without sending anything', async () => {
  const { server, user } = await openProposal();

  await user.click(screen.getByRole('button', { name: 'Discard' }));

  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(server.sent(route)).toHaveLength(0);
});

it.each([409, 422])('closes and loads the new state when the harbour changed (%i)', async (status) => {
  const { server, user } = await openProposal();
  server.on(route, () => {
    server.board.calls = [call({ priority: 4 })];
    return { status, body: {} };
  });

  await user.click(screen.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(screen.getByRole('button', { name: /Aurora.*Priority 4/ })).toBeInTheDocument();
});

it('keeps the proposal when accepting or planning again fails for another reason', async () => {
  const { server, user } = await openProposal();
  server.fail(route, 500);
  server.on('GET /api/day-plan', () => 'offline');

  await user.click(screen.getByRole('button', { name: 'Accept plan' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  await user.click(screen.getByRole('button', { name: 'Plan the day' }));

  await waitFor(() => {
    expect(server.sent('GET /api/day-plan')).toHaveLength(2);
  });
  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  expect(screen.getByRole('region', { name: 'Day plan' })).toBeInTheDocument();
});
