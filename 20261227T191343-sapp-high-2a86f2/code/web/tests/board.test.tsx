import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { answer, FakeApi, makeCall } from './fakeApi';
import { linkValue, openBoard } from './openBoard';

const planned = makeCall({ id: 'p1', vesselName: 'Borealis', status: 'Planned', plannedBerth: 'A', plannedArrival: '2027-03-01T08:00:00Z' });

describe('the board', () => {
  it('starts at the midnight before the first call to plan and stays there', async () => {
    const api = new FakeApi([makeCall(), makeCall({ id: 'c2', requestedArrival: '2027-03-05T10:00:00Z' })]);
    api.onSaveCall = () => api.plan('c1', 'B', '2027-03-01T16:45:00Z');
    const user = openBoard();
    await user.click(await screen.findByRole('button', { name: /Wants 1 Mar 10:00/ }));
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' });
    const last = api.sent.findLast(({ path }) => path === '/api/board');
    expect(last?.query.get('from')).toBe('2027-03-01T00:00:00Z');
    expect(last?.query.get('to')).toBe('2027-03-03T00:00:00Z');
  });

  it('moves by a day and keeps the start in the link', async () => {
    const api = new FakeApi();
    const user = openBoard('?from=2027-03-01T00:00:00Z');
    await user.click(await screen.findByRole('button', { name: 'Later' }));
    await waitFor(() => {
      expect(linkValue('from')).toBe('2027-03-02T00:00:00Z');
    });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    await waitFor(() => {
      expect(linkValue('from')).toBe('2027-03-01T00:00:00Z');
    });
    expect(api.sent.some(({ query }) => query.get('from') === '2027-03-02T00:00:00Z')).toBe(true);
  });

  it('shows stays as buttons, closures with their reason and the tide with the next high water', async () => {
    const api = new FakeApi([planned]);
    api.board.closures = [{ id: 'x', from: '2027-03-01T12:00:00Z', to: '2027-03-01T13:00:00Z', reason: 'Dredging' }];
    openBoard('?from=2027-03-01T00:00:00Z');
    const chart = within(await screen.findByRole('region', { name: 'Harbour chart' }));
    expect(chart.getByRole('button', { name: 'Borealis, berth A, 1 Mar 08:00' })).toHaveTextContent('Borealis');
    expect(chart.getByText('Dredging')).toBeVisible();
    expect(chart.getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  });

  it('lists the calls to plan apart from the calls to replan', async () => {
    new FakeApi([makeCall(), makeCall({ id: 'c2', vesselName: 'Meridian', status: 'NeedsReplan', priority: 5 }), planned]);
    openBoard();
    const waiting = within(await screen.findByRole('list', { name: 'Waiting' })).getAllByRole('button');
    const toReplan = within(screen.getByRole('list', { name: 'Needs a new plan' })).getAllByRole('button');
    expect(waiting).toHaveLength(1);
    expect(waiting[0]).toHaveAccessibleName(/Aurora.*Priority 3/);
    expect(toReplan).toHaveLength(1);
    expect(toReplan[0]).toHaveAccessibleName(/Meridian.*Priority 5/);
  });

  it('says so when there is nothing to plan', async () => {
    new FakeApi();
    openBoard();
    expect(await screen.findAllByText('Nothing here')).toHaveLength(2);
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('tells that it loads, that loading failed, and tries again', async () => {
    const api = new FakeApi();
    api.onBoard = () => answer(500);
    const user = openBoard('?from=2027-03-01T00:00:00Z');
    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    api.onBoard = () => answer(200, api.board);
    await user.click(screen.getByRole('button', { name: 'Try again' }));
    expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
