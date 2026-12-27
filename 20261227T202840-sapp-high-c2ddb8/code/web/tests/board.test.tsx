import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import { button, call, Harbour, json, openBoard, planned } from './harbour';

let harbour: Harbour;

beforeEach(() => {
  harbour = new Harbour();
});

describe('the board', () => {
  it('shows planned stays, closures, the tide and both lists', async () => {
    harbour.calls = [planned('Maren', 'A', '2027-03-01T08:00:00Z'), call('Petrel'), call('Hav', { status: 'NeedsReplan', priority: 5 })];
    harbour.closures = [{ id: 'closed', from: '2027-03-01T12:00:00Z', to: '2027-03-01T13:00:00Z', reason: 'Dredging' }];
    openBoard();

    const chart = within(await screen.findByRole('region', { name: 'Harbour chart' }));
    expect(chart.getByRole('button', { name: 'Maren, berth A, 1 Mar 08:00' })).toHaveTextContent('Maren');
    expect(chart.getByText('Dredging')).toBeVisible();
    expect(chart.getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
    const waiting = within(screen.getByRole('list', { name: 'Waiting' }));
    expect(waiting.getByRole('button', { name: /Petrel.*Priority 3/ })).toBeVisible();
    const toReplan = within(screen.getByRole('list', { name: 'Needs a new plan' }));
    expect(toReplan.getByRole('button', { name: /Hav.*Priority 5/ })).toBeVisible();
    expect(screen.getByRole('heading', { level: 1, name: 'Slack Water' })).toBeVisible();
  });

  it('says so when a list is empty', async () => {
    openBoard();

    expect(await screen.findByRole('list', { name: 'Waiting' })).toHaveTextContent('Nothing here');
    expect(screen.getByRole('list', { name: 'Needs a new plan' })).toHaveTextContent('Nothing here');
    expect(await button('Plan the day')).toBeDisabled();
  });

  it('opens on the first day with work and keeps it until the planner moves', async () => {
    harbour.calls = [
      call('Late', { requestedArrival: '2027-03-04T01:00:00Z' }),
      call('Early', { requestedArrival: '2027-03-02T23:00:00Z' }),
    ];
    const { user, search } = openBoard('/');

    await screen.findByText('2 Mar 00:00 to 4 Mar 00:00 UTC');
    harbour.calls = [];
    await user.click(await button('Later'));

    await screen.findByText('3 Mar 00:00 to 5 Mar 00:00 UTC');
    expect(search().get('from')).toBe('2027-03-03T00:00:00Z');
    await user.click(await button('Earlier'));
    await user.click(await button('Earlier'));
    await screen.findByText('1 Mar 00:00 to 3 Mar 00:00 UTC');
    expect(harbour.requests.at(-1)?.request).toBe('GET /api/board?from=2027-03-01T00%3A00%3A00Z&to=2027-03-03T00%3A00%3A00Z');
  });

  it('shows that it loads, that it failed, and loads again when asked', async () => {
    const working = harbour.answers.get('GET /api/board') ?? (() => json({}));
    harbour.answers.set('GET /api/board', () => json({}, 500));
    harbour.calls = [call('Petrel')];
    const { user } = openBoard();

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    harbour.answers.set('GET /api/board', working);
    await user.click(await button('Try again'));

    expect(await button(/Petrel/)).toBeVisible();
    await waitFor(() => {
      expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    });
  });
});
