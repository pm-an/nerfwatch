import { screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, expect, test, vi } from 'vitest';
import { call, json, lateAnswer, planned, type FakeHarbour } from './harbour';
import { findButton, findRegion, openBoard, startHarbour } from './openBoard';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = startHarbour();
  harbour.calls = [call('1', 'Aurora', { priority: 3 }), call('2', 'Borealis', { status: 'NeedsReplan' })];
});

afterEach(() => {
  vi.unstubAllGlobals();
});

test('a chosen ship is in the address, shows its water and gets its suggested slot', async () => {
  const { user, router } = openBoard();
  await user.click(await findButton(/Aurora/));

  const panel = await findRegion('Plan Aurora');
  expect(router.state.location.search.call).toBe('1');
  expect(within(panel).getByText('1 Mar 15:45 to 1 Mar 22:05')).toBeVisible();
  expect(await within(panel).findByText('Berth B, 1 Mar 16:45')).toBeVisible();

  harbour.onSave = () => {
    harbour.calls = [planned('1', 'Aurora', 'B', '2027-03-01T16:45:00Z')];
    return json(harbour.calls[0]);
  };
  await user.click(await findButton('Accept suggestion'));

  expect(await findButton('Aurora, berth B, 1 Mar 16:45')).toBeVisible();
  expect(harbour.saves).toMatchObject([
    { method: 'PUT', path: '/api/calls/1/plan', body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 } },
  ]);
});

test('a link opens the same ship, also when nothing fits', async () => {
  harbour.slot = null;
  openBoard('&call=2');

  const panel = await findRegion('Plan Borealis');

  expect(await within(panel).findByText('No slot fits in the next 48 hours')).toBeVisible();
  expect(within(panel).queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
});

test.each(['', '2027-03-01', '2027-02-30 10:00', '2027-03-01T16:45'])('refuses %j as a time and sends nothing', async (text) => {
  const { user } = openBoard('&call=1');
  const field = await screen.findByLabelText('Arrival (UTC)');
  await user.type(field, `${text}{Enter}`);

  expect(field).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
  expect(harbour.saves).toEqual([]);
});

test('a plan that breaks rules names all of them and keeps what was entered', async () => {
  harbour.onSave = () => json({ violations: ['tide.unknown', 'berth.power'] }, 422);
  const { user } = openBoard('&call=1');
  await user.selectOptions(await screen.findByLabelText('Berth'), 'C');
  await user.type(screen.getByLabelText('Arrival (UTC)'), '2027-03-01 16:45');
  await user.click(await findButton('Save plan'));

  const alert = await screen.findByRole('alert');
  expect(alert).toHaveTextContent('The tide is not known for the whole visit.');
  expect(alert).toHaveTextContent('The berth has no shore power.');
  expect(screen.getByLabelText('Berth')).toHaveValue('C');
  expect(screen.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 16:45');
  expect(harbour.saves[0]?.body).toEqual({ berth: 'C', arrival: '2027-03-01T16:45:00.000Z', expectedRevision: 1 });
});

test('a change by someone else is told, and saving again uses the new revision', async () => {
  harbour.onSave = () => {
    harbour.calls = [call('1', 'Aurora', { revision: 7 })];
    return json({}, 409);
  };
  const { user } = openBoard('&call=1');
  await user.click(await findButton('Accept suggestion'));
  expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');

  harbour.onSave = undefined;
  await user.click(await findButton('Accept suggestion'));

  await waitFor(() => {
    expect(harbour.saves[1]?.body).toMatchObject({ expectedRevision: 7 });
  });
});

test('a ship that someone else cancelled is told too', async () => {
  harbour.onSave = () => {
    harbour.calls = [];
    return json({}, 409);
  };
  const { user } = openBoard('&call=1');
  await user.click(await findButton('Accept suggestion'));

  expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
  expect(screen.queryByRole('region', { name: 'Plan Aurora' })).not.toBeInTheDocument();
});

test('any other failure keeps what was entered', async () => {
  harbour.onSave = () => new Response('Bad gateway', { status: 502 });
  const { user } = openBoard('&call=1');
  await user.type(await screen.findByLabelText('Arrival (UTC)'), '2027-03-01 16:45{Enter}');

  expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
  expect(screen.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 16:45');
});

test('one save runs at a time', async () => {
  const answer = lateAnswer();
  harbour.onSave = () => answer.promise;
  const { user } = openBoard('&call=1');
  await user.type(await screen.findByLabelText('Arrival (UTC)'), '2027-03-01 16:45');
  await user.click(await findButton('Accept suggestion'));
  await user.click(await findButton('Accept suggestion'));
  await user.click(await findButton('Save plan'));
  await user.click(await findButton('Plan the day'));

  expect(harbour.saves).toHaveLength(1);
  expect(harbour.requests.some((request) => request.path === '/api/day-plan')).toBe(false);
  answer.send(json({}));
});
