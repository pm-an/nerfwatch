import { screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { answer, call, FakeApi, planned } from './fakeApi';
import { openBoard } from './openBoard';

let api: FakeApi;

beforeEach(() => {
  api = new FakeApi();
});

afterEach(() => {
  vi.unstubAllGlobals();
});

const chart = () => screen.findByRole('region', { name: 'Harbour chart' });
const lastPeriod = () => api.requests.findLast((request) => request.path === '/api/board')?.query.get('from');

describe('the board', () => {
  it('opens at the midnight before the first ship that needs a place', async () => {
    api.calls = [call('1', 'Alba', { requestedArrival: '2027-03-02T09:00:00Z' }), call('2', 'Brita', { status: 'NeedsReplan', requestedArrival: '2027-03-01T23:59:00Z' })];
    openBoard();

    expect(await screen.findByText('1 Mar 00:00 to 3 Mar 00:00 UTC')).toBeVisible();
    expect(screen.getByRole('heading', { level: 1, name: 'Slack Water' })).toBeVisible();
    expect(lastPeriod()).toBe('2027-03-01T00:00:00.000Z');
  });

  it('opens at today when nobody needs a place', async () => {
    api.calls = [planned('1', 'Alba', 'A', '2027-03-01T08:00:00Z')];
    openBoard();

    await chart();
    expect(lastPeriod()).toBe(`${new Date().toISOString().slice(0, 10)}T00:00:00.000Z`);
  });

  it('keeps its period when the first ship gets a place', async () => {
    api.calls = [call('1', 'Alba'), call('2', 'Brita', { requestedArrival: '2027-03-05T09:00:00Z' })];
    const { user } = openBoard('/?call=1');
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));

    expect(await screen.findByRole('button', { name: 'Alba, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(screen.getByText('1 Mar 00:00 to 3 Mar 00:00 UTC')).toBeVisible();
  });

  it('moves by a day at a time and keeps the period in the address', async () => {
    const { user, search } = openBoard('/?from=2027-03-01T12:00:00Z&call=1');

    await chart();
    await user.click(screen.getByRole('button', { name: 'Later' }));
    await waitFor(() => {
      expect(lastPeriod()).toBe('2027-03-02T12:00:00.000Z');
    });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    await user.click(screen.getByRole('button', { name: 'Earlier' }));

    await waitFor(() => {
      expect(search().get('from')).toBe('2027-02-28T12:00:00.000Z');
    });
    expect(search().get('call')).toBe('1');
  });

  it('shows planned ships as buttons, closures with their reason and the next high water', async () => {
    api.calls = [planned('1', 'Alba', 'A', '2027-03-01T16:45:00Z')];
    api.closures = [{ id: 'c', from: '2027-03-01T10:00:00Z', to: '2027-03-01T11:00:00Z', reason: 'Dredging' }];
    openBoard('/?from=2027-03-01T00:00:00Z');

    const region = within(await chart());
    expect(region.getByRole('button', { name: 'Alba, berth A, 1 Mar 16:45' })).toBeVisible();
    expect(region.getByText(/Dredging/)).toBeVisible();
    expect(region.getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  });

  it('lists the ships that need a place by what they need', async () => {
    api.calls = [call('1', 'Alba', { priority: 5 })];
    openBoard();

    expect(within(await screen.findByRole('list', { name: 'Waiting' })).getByRole('button', { name: /Alba.*Priority 5/ })).toBeVisible();
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByText('Nothing here')).toBeVisible();
  });

  it('says that it is loading, and offers another try when that fails', async () => {
    api.calls = [call('1', 'Alba')];
    api.answerOnce('GET /api/board', answer({}, 500));
    const { user } = openBoard();

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('button', { name: /Alba/ })).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
