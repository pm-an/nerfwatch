import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { open } from './open';
import { FakeServer, MIDNIGHT, call, planned } from './server';

const chart = () => screen.findByRole('region', { name: 'Harbour chart' });
const list = (name: string) => screen.findByRole('list', { name });

describe('the period', () => {
  it('starts at the midnight before the earliest request of an open call', async () => {
    const server = new FakeServer();
    server.board.calls = [
      call({ id: 'late', requestedArrival: '2027-03-04T08:00:00Z' }),
      call({ id: 'early', requestedArrival: '2027-03-02T23:59:00Z', status: 'NeedsReplan' }),
      planned({ id: 'planned', requestedArrival: '2027-02-01T10:00:00Z' }),
    ];
    open();

    await chart();

    expect(server.sent('GET /api/board').at(-1)?.search.get('from')).toBe('2027-03-02T00:00:00.000Z');
    expect(server.sent('GET /api/board').at(-1)?.search.get('to')).toBe('2027-03-04T00:00:00.000Z');
  });

  it('starts today when no call is open', async () => {
    vi.useFakeTimers({ now: Date.parse('2027-05-06T07:08:00Z'), toFake: ['Date'] });
    const server = new FakeServer();
    open();

    await chart();

    expect(server.sent('GET /api/board').at(-1)?.search.get('from')).toBe('2027-05-06T00:00:00.000Z');
    vi.useRealTimers();
  });

  it('moves by 24 hours and keeps the chosen call', async () => {
    const server = new FakeServer();
    server.board.calls = [call()];
    const { user, search } = open(`/?from=${MIDNIGHT}&call=aurora`);
    await chart();

    await user.click(screen.getByRole('button', { name: 'Later' }));
    await waitFor(() => {
      expect(search().get('from')).toBe('2027-03-02T00:00:00.000Z');
    });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    await user.click(screen.getByRole('button', { name: 'Earlier' }));

    await waitFor(() => {
      expect(search().get('from')).toBe('2027-02-28T00:00:00.000Z');
    });
    expect(search().get('call')).toBe('aurora');
    expect(server.sent('GET /api/board').at(-1)?.search.get('from')).toBe('2027-02-28T00:00:00.000Z');
  });
});

describe('the chart', () => {
  it('has a button for every planned stay in view, also when only its transit is', async () => {
    const server = new FakeServer();
    server.board.calls = [
      planned(),
      planned({ id: 'leaving', vesselName: 'Leaving', plannedArrival: '2027-02-28T20:30:00Z' }),
      planned({ id: 'gone', vesselName: 'Gone', plannedArrival: '2027-02-28T20:00:00Z' }),
      call({ id: 'replan', vesselName: 'Lost', status: 'NeedsReplan', plannedBerth: 'B', plannedArrival: '2027-03-01T16:45:00Z' }),
    ];
    open(`/?from=${MIDNIGHT}`);

    const buttons = within(await chart()).getAllByRole('button');

    expect(buttons.map((button) => button.getAttribute('aria-label'))).toEqual([
      'Leaving, berth B, 28 Feb 20:30',
      'Aurora, berth B, 1 Mar 16:45',
    ]);
  });

  it('names the reason of every closure in view and describes the next high water', async () => {
    const server = new FakeServer();
    server.board.closures = [
      { id: 'one', from: '2027-03-01T10:00:00Z', to: '2027-03-01T12:00:00Z', reason: 'Dredging' },
      { id: 'two', from: '2027-03-05T10:00:00Z', to: '2027-03-05T12:00:00Z', reason: 'Regatta' },
    ];
    open('/?from=2027-03-01T07:00:00Z');

    const region = await chart();

    expect(region).toHaveTextContent('1 Mar 10:00 to 1 Mar 12:00: Dredging');
    expect(region).not.toHaveTextContent('Regatta');
    expect(within(region).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription(
      'Next high water 4.2 m at 1 Mar 18:55',
    );
  });
});

describe('the lists', () => {
  it('separate waiting calls from calls to replan and open a call', async () => {
    const server = new FakeServer();
    server.board.calls = [call({ priority: 3 }), call({ id: 'borealis', vesselName: 'Borealis', status: 'NeedsReplan' })];
    const { user, search } = open();

    const waiting = within(await list('Waiting')).getAllByRole('button');
    const replan = within(await list('Needs a new plan')).getAllByRole('button');
    expect(waiting).toHaveLength(1);
    expect(waiting[0]).toHaveAccessibleName(/Aurora.*Priority 3/);
    expect(replan).toHaveLength(1);
    expect(replan[0]).toHaveAccessibleName(/Borealis.*Priority 1/);

    await user.click(screen.getByRole('button', { name: /Aurora/ }));

    expect(await screen.findByRole('region', { name: 'Plan Aurora' })).toHaveFocus();
    expect(search().get('call')).toBe('aurora');
  });

  it('say so when they are empty', async () => {
    new FakeServer();
    open();

    expect(await list('Waiting')).toHaveTextContent('Nothing here');
    expect(await list('Needs a new plan')).toHaveTextContent('Nothing here');
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});

describe('loading', () => {
  it('is announced, and a failure can be tried again', async () => {
    const server = new FakeServer();
    server.fail('GET /api/board', 500);
    const { user } = open();

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    server.restore('GET /api/board');
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    await chart();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });
});
