import { cleanup, screen, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { call, FakeHarbour } from './fakeHarbour';
import { renderBoard } from './renderBoard';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
  harbour.calls = [
    call('Tern', { status: 'Planned', plannedBerth: 'A', plannedArrival: '2027-03-01T16:45:00Z' }),
    call('Gannet', { priority: 4 }),
  ];
  harbour.install();
});

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const boardPeriods = () => harbour.sent.filter((request) => request.path === '/api/board').map((request) => request.query.get('from'));

describe('the board', () => {
  it('shows that it loads, then the planned stays, the closures and the tide', async () => {
    renderBoard();

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    const chart = await screen.findByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByRole('button', { name: 'Tern, berth A, 1 Mar 16:45' })).toHaveTextContent('Tern');
    expect(within(chart).getByText('Dredging')).toBeInTheDocument();
    expect(within(chart).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  });

  it('lists waiting calls with their priority and says when a list is empty', async () => {
    renderBoard();

    const waiting = await screen.findByRole('list', { name: 'Waiting' });
    expect(within(waiting).getByRole('button', { name: /Gannet.*Priority 4/ })).toBeInTheDocument();
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByText('Nothing here')).toBeInTheDocument();
  });

  it('starts at the midnight before the earliest ship that waits, and moves by a day', async () => {
    const user = renderBoard();
    await screen.findByRole('region', { name: 'Harbour chart' });
    expect(boardPeriods().at(-1)).toBe('2027-03-01T00:00:00.000Z');

    await user.click(screen.getByRole('button', { name: 'Later' }));
    await screen.findByText('2 Mar 00:00 to 4 Mar 00:00, UTC');
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    await user.click(screen.getByRole('button', { name: 'Earlier' }));

    expect(await screen.findByText('28 Feb 00:00 to 2 Mar 00:00, UTC')).toBeInTheDocument();
    expect(window.location.search).toContain('from=2027-02-28');
  });

  it('takes the period from the address', async () => {
    renderBoard('/?from=2027-03-01T12:00:00Z');

    expect(await screen.findByText('1 Mar 12:00 to 3 Mar 12:00, UTC')).toBeInTheDocument();
    expect(boardPeriods()).toEqual(['2027-03-01T12:00:00.000Z']);
  });

  it('says that loading failed and loads again on request', async () => {
    harbour.down = true;
    const user = renderBoard();
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    harbour.down = false;
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeInTheDocument();
  });
});
