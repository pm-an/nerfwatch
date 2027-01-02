import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, harbourWith, openBoard } from './harbour';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const planned = call('p', 'Northern Star', { status: 'Planned', plannedBerth: 'A', plannedArrival: '2027-03-01T16:45:00Z', revision: 2 });

describe('the board', () => {
  it('opens at the midnight before the first ship that still needs a plan', async () => {
    harbourWith({ calls: [call('w', 'Aurora', { requestedArrival: '2027-03-02T10:00:00Z' }), planned] });
    const page = openBoard();

    await waitFor(() => { expect(page.search().get('from')).toBe('2027-03-02T00:00:00.000Z'); });
  });

  it('moves the period by a day', async () => {
    harbourWith();
    const page = openBoard('/?from=2027-03-01T00:00:00Z');
    await page.chart();

    await page.user.click(screen.getByRole('button', { name: 'Later' }));
    await waitFor(() => { expect(page.search().get('from')).toBe('2027-03-02T00:00:00.000Z'); });
    await page.user.click(screen.getByRole('button', { name: 'Earlier' }));

    await waitFor(() => { expect(page.search().get('from')).toBe('2027-03-01T00:00:00.000Z'); });
  });

  it('draws planned stays, closures and the tide', async () => {
    harbourWith({
      calls: [planned],
      closures: [{ id: 'c', from: '2027-03-01T08:00:00Z', to: '2027-03-01T10:00:00Z', reason: 'Dredging' }],
    });
    const chart = within(await openBoard('/?from=2027-03-01T00:00:00Z').chart());

    expect(chart.getByRole('button', { name: 'Northern Star, berth A, 1 Mar 16:45' })).toBeInTheDocument();
    expect(chart.getByText('Northern Star')).toBeInTheDocument();
    expect(chart.getByText('Dredging')).toBeInTheDocument();
    expect(chart.getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  });

  it('lists the calls that wait and those to replan', async () => {
    harbourWith({ calls: [call('w', 'Aurora'), call('r', 'Borealis', { status: 'NeedsReplan', priority: 5 })] });
    openBoard('/?from=2027-03-01T00:00:00Z');

    const waiting = await screen.findByRole('list', { name: 'Waiting' });
    const replan = screen.getByRole('list', { name: 'Needs a new plan' });

    expect(within(waiting).getByRole('button', { name: /Aurora.*Priority 3/ })).toBeInTheDocument();
    expect(within(replan).getByRole('button', { name: /Borealis.*Priority 5/ })).toBeInTheDocument();
  });

  it('says when a list is empty and then has nothing to plan', async () => {
    harbourWith();
    openBoard('/?from=2027-03-01T00:00:00Z');

    expect(within(await screen.findByRole('list', { name: 'Waiting' })).getByText('Nothing here')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('shows a failed load and tries again', async () => {
    const harbour = harbourWith({ boardDown: true });
    const page = openBoard('/?from=2027-03-01T00:00:00Z');
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    harbour.boardDown = false;
    await page.user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await page.chart()).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
