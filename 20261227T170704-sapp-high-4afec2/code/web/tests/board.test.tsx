import { screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FakeHarbour, json, newCall, problem } from './harbour';
import { heldBack, openBoard } from './openBoard';

const planned = newCall({ id: 'call-kestrel', vesselName: 'Kestrel', status: 'Planned', plannedBerth: 'B', plannedArrival: '2027-03-01T16:45:00Z' });
const chart = () => screen.findByRole('region', { name: 'Harbour chart' });

afterEach(() => { vi.useRealTimers(); });

describe('the visible period', () => {
  it('opens at the midnight before the earliest open call and stays there', async () => {
    const early = newCall();
    const late = newCall({ id: 'late', vesselName: 'Late', requestedArrival: '2027-03-05T10:00:00Z' });
    const harbour = new FakeHarbour({ calls: [late, early] });
    const { user } = openBoard(harbour);
    expect(await screen.findByText('1 Mar 00:00 to 3 Mar 00:00')).toBeVisible();
    await chart();
    expect(harbour.sent('GET board').at(-1)?.query.get('from')).toBe('2027-03-01T00:00:00.000Z');
    expect(harbour.sent('GET board').at(-1)?.query.get('to')).toBe('2027-03-03T00:00:00.000Z');

    harbour.replies.set('PUT plan', () => json(harbour.plan(early.id, 'B', '2027-03-01T16:45:00Z')));
    await user.click(await screen.findByRole('button', { name: /Aurora/ }));
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(screen.getByText('1 Mar 00:00 to 3 Mar 00:00')).toBeVisible();
  });

  it('opens today when no call is open', async () => {
    vi.useFakeTimers({ now: new Date('2027-05-06T15:00:00Z'), toFake: ['Date'] });
    openBoard(new FakeHarbour());
    expect(await screen.findByText('6 May 00:00 to 8 May 00:00')).toBeVisible();
  });

  it('follows the address and moves by a day', async () => {
    const { user, search } = openBoard(new FakeHarbour(), '/?from=2027-03-01T06:00:00Z');
    await user.click(await screen.findByRole('button', { name: 'Later' }));
    expect(await screen.findByText('2 Mar 06:00 to 4 Mar 06:00')).toBeVisible();
    expect(search()).toEqual({ from: '2027-03-02T06:00:00.000Z' });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    expect(await screen.findByText('1 Mar 06:00 to 3 Mar 06:00')).toBeVisible();
  });
});

describe('the chart', () => {
  it('shows planned stays in view as buttons and closures with their reason', async () => {
    const gone = newCall({ id: 'gone', vesselName: 'Gone', status: 'Planned', plannedBerth: 'A', plannedArrival: '2027-03-04T16:45:00Z' });
    const closures = [{ id: 'fog', from: '2027-03-01T09:00:00Z', to: '2027-03-01T11:00:00Z', reason: 'Fog on the river' }];
    openBoard(new FakeHarbour({ calls: [planned, gone], closures }), '/?from=2027-03-01T00:00:00Z');
    const region = within(await chart());
    expect(region.getAllByRole('button').map((button) => button.getAttribute('aria-label'))).toEqual(['Kestrel, berth B, 1 Mar 16:45']);
    expect(region.getByText(/Fog on the river/)).toBeVisible();
  });

  it.each([
    ['2027-03-01T00:00:00Z', 'Next high water 4.4 m at 1 Mar 06:30'],
    ['2027-03-01T06:31:00Z', 'Next high water 4.2 m at 1 Mar 18:55'],
  ])('describes the tide from %s on', async (from, text) => {
    openBoard(new FakeHarbour(), `/?from=${from}`);
    expect(await screen.findByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription(text);
  });

  it('says so when the tide is not known', async () => {
    openBoard(new FakeHarbour({ tides: [] }), '/?from=2027-03-01T00:00:00Z');
    expect(await screen.findByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('The tide is not known from here on.');
  });
});

describe('the lists', () => {
  it('keeps waiting calls apart from calls to replan', async () => {
    const replan = newCall({
      id: 'call-tern', vesselName: 'Tern', status: 'NeedsReplan', priority: 5, plannedBerth: 'A', plannedArrival: '2027-03-01T10:00:00Z',
    });
    openBoard(new FakeHarbour({ calls: [newCall(), replan] }));
    const waiting = within(await screen.findByRole('list', { name: 'Waiting' }));
    const again = within(screen.getByRole('list', { name: 'Needs a new plan' }));
    expect(waiting.getAllByRole('button')).toHaveLength(1);
    expect(waiting.getByRole('button', { name: /Aurora.*Priority 3/ })).toBeVisible();
    expect(again.getByRole('button', { name: /Tern.*Priority 5/ })).toBeVisible();
    expect(within(await chart()).queryByRole('button')).toBeNull();
  });

  it('says when a list is empty', async () => {
    openBoard(new FakeHarbour());
    expect(await screen.findByRole('list', { name: 'Waiting' })).toHaveTextContent('Nothing here');
    expect(screen.getByRole('list', { name: 'Needs a new plan' })).toHaveTextContent('Nothing here');
  });
});

describe('loading', () => {
  it('has a loading state, a failed state and a way out of it', async () => {
    const harbour = new FakeHarbour();
    const board = heldBack();
    harbour.replies.set('GET board', board.reply);
    const { user } = openBoard(harbour);
    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    board.release(problem(500));
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    harbour.replies.clear();
    await user.click(screen.getByRole('button', { name: 'Try again' }));
    expect(await chart()).toBeVisible();
    await waitFor(() => { expect(screen.queryByRole('alert')).toBeNull(); });
  });
});
