import { screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, expect, test, vi } from 'vitest';
import { call, json, lateAnswer, planned, type FakeHarbour } from './harbour';
import { findButton, findListed, findRegion, openBoard, startHarbour } from './openBoard';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = startHarbour();
  harbour.calls = [call('1', 'Aurora'), call('2', 'Borealis'), call('3', 'Cormorant')];
  harbour.dayPlan = {
    stays: [
      { callId: '2', berth: 'A', arrival: '2027-03-01T18:00:00Z', expectedRevision: 1 },
      { callId: '1', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
    ],
    leftOut: ['3'],
    cost: 1000,
  };
});

afterEach(() => {
  vi.unstubAllGlobals();
});

async function propose() {
  const page = openBoard();
  await page.user.click(await findButton('Plan the day'));
  await findRegion('Day plan');
  return page;
}

test('the proposal is announced, listed in order of arrival and drawn without buttons', async () => {
  const answer = lateAnswer();
  harbour.onDayPlan = () => answer.promise;
  const { user } = openBoard();
  await user.click(await findButton('Plan the day'));
  expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
  answer.send(json(harbour.dayPlan));

  expect(await findListed('Proposed stays')).toEqual(['Aurora, berth B, 1 Mar 16:45', 'Borealis, berth A, 1 Mar 18:00']);
  expect(await findListed('Left out')).toEqual(['Cormorant']);
  const chart = await findRegion('Harbour chart');
  expect(within(chart).getByText('Aurora')).toBeVisible();
  expect(within(chart).queryByRole('button')).not.toBeInTheDocument();
  expect(screen.queryByRole('status')).not.toBeInTheDocument();
});

test('a ship that came in while the page was open has a name in the proposal', async () => {
  const { user } = openBoard();
  const start = await findButton('Plan the day');
  harbour.calls = [...harbour.calls, call('4', 'Newcomer')];
  harbour.dayPlan = { ...harbour.dayPlan, leftOut: ['4'] };
  await user.click(start);

  expect(await findListed('Left out')).toEqual(['Newcomer']);
});

test('accepting saves the whole proposal and shows the new stays', async () => {
  const { user } = await propose();
  harbour.onSave = () => {
    harbour.calls = [planned('1', 'Aurora', 'B', '2027-03-01T16:45:00Z')];
    return json({ calls: harbour.calls });
  };
  await user.click(await findButton('Accept plan'));

  expect(await findButton('Aurora, berth B, 1 Mar 16:45')).toBeVisible();
  await waitFor(() => {
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });
  expect(harbour.saves).toMatchObject([{ method: 'PUT', path: '/api/day-plan', body: { stays: harbour.dayPlan.stays } }]);
});

test('discarding sends nothing', async () => {
  const { user } = await propose();
  await user.click(await findButton('Discard'));

  await waitFor(() => {
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });
  expect(harbour.saves).toEqual([]);
});

test('a proposal without stays cannot be accepted', async () => {
  harbour.dayPlan = { stays: [], leftOut: ['1', '2', '3'], cost: 0 };
  await propose();

  expect(await findButton('Accept plan')).toBeDisabled();
});

test.each([409, 422])('a harbour that changed (%i) closes the proposal and shows the new state', async (status) => {
  const { user } = await propose();
  harbour.onSave = () => {
    harbour.calls = [call('9', 'Newcomer')];
    return json({ violations: [] }, status);
  };
  await user.click(await findButton('Accept plan'));

  expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(await findButton(/Newcomer/)).toBeVisible();
});

test('any other failure to save keeps the proposal', async () => {
  const { user } = await propose();
  harbour.onSave = () => json({}, 500);
  await user.click(await findButton('Accept plan'));

  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  expect(await findRegion('Day plan')).toBeVisible();
});

test('a proposal that fails is told', async () => {
  harbour.onDayPlan = () => json({}, 500);
  const { user } = openBoard();
  await user.click(await findButton('Plan the day'));

  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
});
