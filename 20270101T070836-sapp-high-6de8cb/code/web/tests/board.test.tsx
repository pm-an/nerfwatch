import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { call, FakeHarbour, open } from './harbour';

const chart = () => screen.findByRole('region', { name: 'Harbour chart' });

describe('the board', () => {
  it('starts on the day of the earliest open call and lists the calls by state', async () => {
    const harbour = new FakeHarbour();
    await open(harbour);

    const waiting = await screen.findByRole('list', { name: 'Waiting' });
    expect(within(waiting).getByRole('button', { name: /Tern.*Priority 3/ })).toBeInTheDocument();
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByText('Nothing here')).toBeInTheDocument();
    await waitFor(() => {
      expect(harbour.sent.map((request) => request.url)).toContainEqual(
        expect.stringContaining('from=2027-03-01T00%3A00%3A00Z&to=2027-03-03T00%3A00%3A00Z'),
      );
    });
  });

  it('shows planned stays as buttons, closures as text and the next high water with the tide', async () => {
    const harbour = new FakeHarbour();
    harbour.calls = [
      call('skua', 'Skua', { status: 'Planned', plannedBerth: 'A', plannedArrival: '2027-03-01T16:45:00Z' }),
    ];
    await open(harbour, '/?from=2027-03-01T00:00:00Z');

    const region = await chart();
    expect(within(region).getByRole('button', { name: 'Skua, berth A, 1 Mar 16:45' })).toHaveTextContent('Skua');
    expect(within(region).getByText('Fog bank')).toBeInTheDocument();
    expect(within(region).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription(
      'Next high water 4.4 m at 1 Mar 06:30',
    );
  });

  it('moves by a day with Earlier and Later', async () => {
    const user = await open(new FakeHarbour(), '/?from=2027-03-02T00:00:00Z');
    await chart();

    await user.click(screen.getByRole('button', { name: 'Later' }));
    await waitFor(() => {
      expect(new URLSearchParams(window.location.search).get('from')).toBe('2027-03-03T00:00:00Z');
    });
    await user.click(screen.getByRole('button', { name: 'Earlier' }));
    await waitFor(() => {
      expect(new URLSearchParams(window.location.search).get('from')).toBe('2027-03-02T00:00:00Z');
    });
  });

  it('says that it is loading, and offers another try after a failure', async () => {
    const harbour = new FakeHarbour();
    harbour.failures.set('GET /api/board', { status: 500, body: {} });
    const user = await open(harbour);

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    harbour.failures.clear();
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await chart()).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
