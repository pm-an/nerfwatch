import { screen, within } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { aurora, FakeApi, harbour, json, later, ostara, pelican } from './fakeApi';
import { renderBoard } from './renderBoard';

describe('board', () => {
  let api: FakeApi;
  beforeEach(() => {
    api = new FakeApi();
  });

  it('draws planned stays, closures and the tide', async () => {
    renderBoard(api);

    expect(await screen.findByRole('button', { name: 'Ostara, berth A, 1 Mar 08:00' })).toBeVisible();
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Ostara')).toBeVisible();
    expect(within(chart).getByText('Dredging')).toBeVisible();
    expect(within(chart).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
    expect(screen.getByRole('heading', { level: 1, name: 'Slack Water' })).toBeVisible();
  });

  it('lists the calls that wait and the calls to replan', async () => {
    api.board = () => json({ ...harbour, calls: [aurora, pelican] });
    renderBoard(api);

    const waiting = await screen.findByRole('list', { name: 'Waiting' });
    const toReplan = screen.getByRole('list', { name: 'Needs a new plan' });
    expect(within(waiting).getByRole('button', { name: /Aurora.*Priority 3/ })).toBeVisible();
    expect(within(toReplan).getByRole('button', { name: /Pelican.*Priority 5/ })).toBeVisible();
    expect(screen.queryByRole('button', { name: /^Pelican, berth/ })).toBeNull();
  });

  it('says so when the lists are empty, and has nothing to plan', async () => {
    api.board = () => json({ ...harbour, calls: [ostara] });
    renderBoard(api);

    expect(await screen.findAllByText('Nothing here')).toHaveLength(2);
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('opens on the day of the earliest open call and moves by a day', async () => {
    api.board = () => json({ ...harbour, calls: [{ ...aurora, requestedArrival: '2027-03-03T10:00:00Z' }, pelican] });
    const { user } = renderBoard(api, '/');

    expect(await screen.findByText('1 Mar 00:00 to 3 Mar 00:00 UTC')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Later' }));
    expect(await screen.findByText('2 Mar 00:00 to 4 Mar 00:00 UTC')).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    expect(await screen.findByText('28 Feb 00:00 to 2 Mar 00:00 UTC')).toBeVisible();
    expect(api.requests.at(-1)?.path).toBe('/api/board?from=2027-02-28T00%3A00%3A00.000Z&to=2027-03-02T00%3A00%3A00.000Z');
  });

  it('opens on today when no call is open', async () => {
    vi.spyOn(Date, 'now').mockReturnValue(Date.parse('2027-05-04T13:20:00Z'));
    api.board = () => json({ ...harbour, calls: [ostara] });
    renderBoard(api, '/');

    expect(await screen.findByText('4 May 00:00 to 6 May 00:00 UTC')).toBeVisible();
  });

  it('shows that it loads, that loading failed, and tries again', async () => {
    const first = later();
    api.board = first.answer;
    const { user } = renderBoard(api);

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    first.resolve(json({}, 500));
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    api.board = () => json(harbour);
    await user.click(screen.getByRole('button', { name: 'Try again' }));
    expect(await screen.findByRole('button', { name: /^Ostara/ })).toBeVisible();
    expect(screen.queryByRole('alert')).toBeNull();
  });
});
