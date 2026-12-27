import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, expect, it } from 'vitest';
import { FakeHarbour, later, makeBoard, makeCall, makePlanned, openBoard } from './fakeHarbour';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
});

const saveButton = () => screen.getByRole('button', { name: 'Save plan' });
const arrival = () => screen.getByRole('textbox', { name: 'Arrival (UTC)' });
const berth = () => screen.getByRole('combobox', { name: 'Berth' });

async function openCallAndEnter(code: string, time: string) {
  openBoard('/?call=aurora');
  await screen.findByRole('button', { name: 'Accept suggestion' });
  await userEvent.selectOptions(berth(), code);
  await userEvent.clear(arrival());
  await userEvent.type(arrival(), time);
}

it('opens from the list, puts the call in the link and closes again', async () => {
  const { search } = openBoard();
  await userEvent.click(await screen.findByRole('button', { name: /Aurora/ }));

  expect(await screen.findByRole('region', { name: 'Plan Aurora' })).toHaveFocus();
  expect(search().get('call')).toBe('aurora');

  await userEvent.click(screen.getByRole('button', { name: 'Close' }));
  await waitFor(() => {
    expect(screen.queryByRole('region', { name: 'Plan Aurora' })).not.toBeInTheDocument();
  });
  expect(search().has('call')).toBe(false);
});

it('accepts the suggestion', async () => {
  openBoard('/?call=aurora');
  expect(await screen.findByText('Berth B, 1 Mar 16:45')).toBeInTheDocument();
  harbour.board = makeBoard([makePlanned('Aurora', 'B', '2027-03-01T16:45:00Z', { revision: 2 })]);

  await userEvent.click(screen.getByRole('button', { name: 'Accept suggestion' }));

  expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeInTheDocument();
  expect(harbour.saves()).toEqual([
    { method: 'PUT', path: '/api/calls/aurora/plan', body: { berth: 'B', arrival: '2027-03-01T16:45:00.000Z', expectedRevision: 1 } },
  ]);
});

it('has nothing to accept without a slot', async () => {
  harbour.slot = null;
  openBoard('/?call=aurora');

  expect(await screen.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
  expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
});

it('can look for a slot again after a failure', async () => {
  harbour.answerNext('GET', '/api/calls', 'offline');
  openBoard('/?call=aurora');

  await userEvent.click(await screen.findByRole('button', { name: 'Try again' }));

  expect(await screen.findByText('Berth B, 1 Mar 16:45')).toBeInTheDocument();
});

it.each(['1 March', '2027-02-30 10:00', '2027-03-01T10:00'])('sends nothing for the time %s', async (time) => {
  await openCallAndEnter('A', time);
  await userEvent.click(saveButton());

  expect(arrival()).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
  expect(harbour.saves()).toEqual([]);
});

it('names every broken rule and keeps what was entered', async () => {
  await openCallAndEnter('A', '2027-03-01 12:00');
  harbour.answerNext('PUT', '/api/calls', { status: 422, body: { violations: ['channel.depth', 'berth.occupied'] } });
  await userEvent.click(saveButton());

  const alert = await screen.findByRole('alert');
  expect(within(alert).getAllByRole('listitem').map((item) => item.textContent)).toEqual([
    'The channel is too shallow while the ship passes.',
    'The berth is taken or too close to another stay.',
  ]);
  expect(arrival()).toHaveValue('2027-03-01 12:00');
  expect(berth()).toHaveValue('A');
});

it('loads the new state after a conflict, so that saving again works', async () => {
  await openCallAndEnter('A', '2027-03-01 12:00');
  harbour.board = makeBoard([makeCall({ revision: 7 })]);
  harbour.answerNext('PUT', '/api/calls', { status: 409, body: {} });
  await userEvent.click(saveButton());

  expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
  await userEvent.click(saveButton());

  await waitFor(() => {
    expect(harbour.saves()).toHaveLength(2);
  });
  expect(harbour.saves()[1]?.body).toEqual({ berth: 'A', arrival: '2027-03-01T12:00:00.000Z', expectedRevision: 7 });
});

it.each([{ status: 500, body: {} }, 'offline' as const])('keeps what was entered when saving fails', async (answer) => {
  await openCallAndEnter('A', '2027-03-01 12:00');
  harbour.answerNext('PUT', '/api/calls', answer);
  await userEvent.click(saveButton());

  expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
  expect(arrival()).toHaveValue('2027-03-01 12:00');
});

it('starts no second save while one is on its way', async () => {
  await openCallAndEnter('A', '2027-03-01 12:00');
  const save = later();
  harbour.answerNext('PUT', '/api/calls', save.answer);
  await userEvent.dblClick(saveButton());

  await waitFor(() => {
    expect(saveButton()).toBeDisabled();
  });
  expect(screen.getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
  expect(harbour.saves()).toHaveLength(1);
  save.resolve({ status: 200, body: {} });
  await waitFor(() => {
    expect(saveButton()).toBeEnabled();
  });
});

it('finds a planned call that is not in the period', async () => {
  harbour.answerNext('GET', '/api/board', { status: 200, body: makeBoard([]) });
  harbour.board = makeBoard([makePlanned('Aurora', 'A', '2027-03-09T10:00:00Z')]);
  openBoard('/?from=2027-03-01T00:00:00Z&call=aurora');

  expect(await screen.findByRole('region', { name: 'Plan Aurora' })).toHaveTextContent('Planned at berth A, 9 Mar 10:00');
});

it('says when a call is gone', async () => {
  openBoard('/?call=unknown');

  expect(await screen.findByText('This call is no longer on the board.')).toBeInTheDocument();
});
