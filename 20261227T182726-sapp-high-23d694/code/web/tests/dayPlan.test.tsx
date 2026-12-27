import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, expect, it } from 'vitest';
import { FakeHarbour, later, makeBoard, makeCall, makePlanned, openBoard } from './fakeHarbour';

const stays = [
  { callId: 'borealis', berth: 'A', arrival: '2027-03-01T18:45:00Z', expectedRevision: 4 },
  { callId: 'aurora', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
];

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
  harbour.board = makeBoard([
    makeCall(),
    makeCall({ id: 'borealis', vesselName: 'Borealis', revision: 4 }),
    makeCall({ id: 'cassiopeia', vesselName: 'Cassiopeia' }),
  ]);
  harbour.dayPlan = { stays, leftOut: ['cassiopeia'], cost: 1 };
});

async function propose() {
  openBoard();
  await userEvent.click(await screen.findByRole('button', { name: 'Plan the day' }));
  return screen.findByRole('region', { name: 'Day plan' });
}

const items = (list: HTMLElement) =>
  within(list)
    .getAllByRole('listitem')
    .map((item) => item.textContent);

it('shows the proposal in order of arrival and as a preview that is no button', async () => {
  const plan = await propose();

  expect(items(within(plan).getByRole('list', { name: 'Proposed stays' }))).toEqual([
    'Aurora, berth B, 1 Mar 16:45',
    'Borealis, berth A, 1 Mar 18:45',
  ]);
  expect(items(within(plan).getByRole('list', { name: 'Left out' }))).toEqual(['Cassiopeia']);
  const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
  expect(chart.getByText('Borealis')).toBeInTheDocument();
  expect(chart.queryByRole('button')).not.toBeInTheDocument();
});

it('says that it is planning and knows ships that came in meanwhile', async () => {
  const proposal = later();
  harbour.answerNext('GET', '/api/day-plan', proposal.answer);
  openBoard();
  await userEvent.click(await screen.findByRole('button', { name: 'Plan the day' }));
  expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');

  harbour.board = makeBoard([...harbour.board.calls, makeCall({ id: 'new', vesselName: 'Newcomer' })]);
  proposal.resolve({ status: 200, body: { stays: [{ ...stays[0], callId: 'new' }], leftOut: [], cost: 0 } });

  const plan = await screen.findByRole('region', { name: 'Day plan' });
  expect(plan).toHaveTextContent('Newcomer, berth A, 1 Mar 18:45');
  expect(within(plan).queryByRole('list', { name: 'Left out' })).not.toBeInTheDocument();
  expect(screen.queryByRole('status')).not.toBeInTheDocument();
});

it('saves the whole proposal and shows the new stays', async () => {
  const plan = await propose();
  harbour.board = makeBoard([makePlanned('Aurora', 'B', '2027-03-01T16:45:00Z')]);
  await userEvent.click(within(plan).getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeInTheDocument();
  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(harbour.saves()).toEqual([{ method: 'PUT', path: '/api/day-plan', body: { stays } }]);
});

it('forgets a proposal without telling the API', async () => {
  const plan = await propose();
  await userEvent.click(within(plan).getByRole('button', { name: 'Discard' }));

  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(harbour.saves()).toEqual([]);
});

it('cannot accept a proposal without stays', async () => {
  harbour.dayPlan = { stays: [], leftOut: ['aurora'], cost: 1 };

  expect(within(await propose()).getByRole('button', { name: 'Accept plan' })).toBeDisabled();
});

it.each([409, 422])('drops a proposal that the harbour outran with a %i', async (status) => {
  const plan = await propose();
  const loads = harbour.boardPeriods().length;
  harbour.answerNext('PUT', '/api/day-plan', { status, body: { violations: ['channel.busy'] } });
  await userEvent.click(within(plan).getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(harbour.boardPeriods().length).toBeGreaterThan(loads);
});

it('keeps the proposal when accepting it or asking for another fails', async () => {
  const plan = await propose();
  harbour.answerNext('PUT', '/api/day-plan', 'offline');
  await userEvent.click(within(plan).getByRole('button', { name: 'Accept plan' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');

  harbour.answerNext('GET', '/api/day-plan', { status: 500, body: {} });
  await userEvent.click(screen.getByRole('button', { name: 'Plan the day' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  expect(plan).toBeInTheDocument();
});
