import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { board, fakeHarbour, skua, tern } from './fakeHarbour';
import { renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('the board', () => {
  it('shows the stays, closures and tide of the period', async () => {
    fakeHarbour();
    renderBoard();

    expect(screen.queryByRole('heading', { level: 1 })).toBeNull();
    const chart = await screen.findByRole('region', { name: 'Harbour chart' });

    expect(screen.getByRole('heading', { level: 1 }).textContent).toBe('Slack Water');
    expect(within(chart).getByRole('button', { name: 'Skua, berth C, 1 Mar 05:00' })).toBeInTheDocument();
    expect(within(chart).getByText('Dredging')).toBeInTheDocument();
    expect(within(chart).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  });

  it('says that the harbour is loading', async () => {
    fakeHarbour({ 'GET /api/board': () => new Promise(() => undefined) });
    renderBoard();

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
  });

  it('offers to try again when the harbour cannot be loaded', async () => {
    let attempts = 0;
    fakeHarbour({ 'GET /api/board': () => (++attempts === 1 ? { status: 500 } : { body: board() }) });
    const { user } = renderBoard();

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeInTheDocument();
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('opens at the midnight before the earliest call still to be planned', async () => {
    const harbour = fakeHarbour();
    const { router } = renderBoard('/');

    await screen.findByRole('region', { name: 'Harbour chart' });

    await waitFor(() => { expect(router.state.location.search).toEqual({ from: '2027-03-01T00:00:00.000Z' }); });
    expect(harbour.sent.at(-1)?.url).toContain('from=2027-03-01T00%3A00%3A00.000Z&to=2027-03-03T00%3A00%3A00.000Z');
  });

  it('moves by a day with Earlier and Later', async () => {
    fakeHarbour();
    const { router, user } = renderBoard();
    await screen.findByRole('region', { name: 'Harbour chart' });

    await user.click(screen.getByRole('button', { name: 'Later' }));
    await waitFor(() => { expect(router.state.location.search).toEqual({ from: '2027-03-02T00:00:00.000Z' }); });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    await user.click(screen.getByRole('button', { name: 'Earlier' }));

    await waitFor(() => { expect(router.state.location.search).toEqual({ from: '2027-02-28T00:00:00.000Z' }); });
  });

  it('lists waiting calls and calls to replan, and says when there are none', async () => {
    fakeHarbour({ 'GET /api/board': () => ({ body: board([tern]) }) });
    renderBoard();

    const waiting = await screen.findByRole('list', { name: 'Waiting' });

    expect(within(waiting).getByRole('button', { name: /Tern.*Priority 3/ })).toBeInTheDocument();
    expect(screen.getByRole('list', { name: 'Needs a new plan' })).toHaveTextContent('Nothing here');
  });

  it('cannot plan a day with nothing to plan', async () => {
    fakeHarbour({ 'GET /api/board': () => ({ body: board([skua]) }) });
    renderBoard();

    await screen.findByRole('region', { name: 'Harbour chart' });

    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});
