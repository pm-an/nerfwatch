import { screen, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import { call, json, planned, type FakeHarbour } from './harbour';
import { findButton, findListed, findRegion, openBoard, openBoardWithoutPeriod, startHarbour } from './openBoard';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = startHarbour();
});

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('the period', () => {
  test('starts at the first midnight before the earliest request that needs a plan and then stays', async () => {
    harbour.calls = [
      call('1', 'Aurora', { requestedArrival: '2027-03-05T10:00:00Z' }),
      call('2', 'Borealis', { requestedArrival: '2027-03-04T23:59:00Z', status: 'NeedsReplan' }),
      planned('3', 'Tern', 'B', '2027-03-01T06:00:00Z'),
    ];
    const { user } = openBoardWithoutPeriod();
    expect(await screen.findByText('4 Mar 00:00 to 6 Mar 00:00 UTC')).toBeVisible();

    harbour.calls = [call('4', 'Early', { requestedArrival: '2027-01-01T00:00:00Z' })];
    harbour.onSave = () => json({}, 409);
    await user.click(await findButton(/Aurora/));
    await user.click(await findButton('Accept suggestion'));

    expect(await findButton(/Early/)).toBeVisible();
    expect(screen.getByText('4 Mar 00:00 to 6 Mar 00:00 UTC')).toBeVisible();
  });

  test('moves by a day and is kept in the address', async () => {
    const { user, router } = openBoard();
    await user.click(await findButton('Later'));
    expect(await screen.findByText('2 Mar 00:00 to 4 Mar 00:00 UTC')).toBeVisible();
    expect(router.state.location.search.from).toBe('2027-03-02T00:00:00.000Z');

    await user.click(await findButton('Earlier'));
    await user.click(await findButton('Earlier'));

    expect(await screen.findByText('28 Feb 00:00 to 2 Mar 00:00 UTC')).toBeVisible();
    expect(harbour.requests.at(-1)?.query.get('to')).toBe('2027-03-02T00:00:00.000Z');
  });
});

describe('the chart', () => {
  test('has a button for every planned stay in view and the reason of every closure', async () => {
    harbour.calls = [
      planned('1', 'Aurora', 'B', '2027-03-01T16:45:00Z'),
      planned('2', 'Later Ship', 'B', '2027-03-03T10:00:00Z'),
      call('3', 'Borealis', { status: 'NeedsReplan', plannedBerth: 'A', plannedArrival: '2027-03-01T10:00:00Z' }),
    ];
    harbour.closures = [
      { id: 'c1', from: '2027-03-01T11:00:00Z', to: '2027-03-01T12:00:00Z', reason: 'Dredging' },
      { id: 'c2', from: '2027-03-03T00:00:00Z', to: '2027-03-03T12:00:00Z', reason: 'Regatta' },
    ];
    openBoard();

    const chart = await findRegion('Harbour chart');

    expect(
      within(chart)
        .getAllByRole('button')
        .map((bar) => bar.getAttribute('aria-label')),
    ).toEqual(['Aurora, berth B, 1 Mar 16:45']);
    expect(within(chart).getByText('Dredging')).toBeVisible();
    expect(within(chart).queryByText('Regatta')).not.toBeInTheDocument();
  });

  test('describes the tide with the next high water', async () => {
    openBoard();

    expect(await screen.findByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription(
      'Next high water 4.4 m at 1 Mar 06:30',
    );
  });
});

describe('the lists', () => {
  test('sort the ships by what they need', async () => {
    harbour.calls = [call('1', 'Aurora', { priority: 3 }), call('2', 'Borealis', { status: 'NeedsReplan' })];
    openBoard();

    expect(await findListed('Waiting')).toEqual([expect.stringContaining('Aurora')]);
    expect(await findListed('Needs a new plan')).toEqual([expect.stringContaining('Borealis')]);
    expect(await findButton(/Aurora.*Priority 3/)).toBeVisible();
  });

  test('say so when they are empty, and then there is no day to plan', async () => {
    openBoard();

    expect(await findListed('Waiting')).toEqual(['Nothing here']);
    expect(await findListed('Needs a new plan')).toEqual(['Nothing here']);
    expect(await findButton('Plan the day')).toBeDisabled();
  });
});

test('loading is announced, and a failure can be tried again', async () => {
  harbour.onBoard = () => json({}, 500);
  const { user } = openBoard();
  expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
  expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

  harbour.onBoard = undefined;
  await user.click(await findButton('Try again'));

  expect(await findRegion('Harbour chart')).toBeVisible();
  expect(screen.queryByRole('alert')).not.toBeInTheDocument();
});
