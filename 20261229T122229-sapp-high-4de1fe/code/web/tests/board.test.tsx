import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { call, FakeApi, harbour, open, planned } from './harbour';

const chart = () => screen.findByRole('region', { name: 'Harbour chart' });

describe('the board', () => {
  it('opens on the day of the earliest call that needs a plan', async () => {
    const api = new FakeApi(harbour([call('1', 'Tern', { requestedArrival: '2027-03-01T22:00:00Z' })]));

    open();
    await chart();

    expect(api.reads.at(-1)).toContain('from=2027-03-01T00%3A00%3A00.000Z&to=2027-03-03T00%3A00%3A00.000Z');
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Slack Water');
  });

  it('shows stays, closures, the tide and the two lists', async () => {
    new FakeApi(
      harbour([
        planned('1', 'Kittiwake', 'B', '2027-03-01T16:45:00Z'),
        call('2', 'Tern'),
        call('3', 'Skua', { status: 'NeedsReplan', priority: 4 }),
      ]),
    );

    open('?from=2027-03-01T00:00:00Z');
    const region = await chart();

    expect(within(region).getByRole('button', { name: 'Kittiwake, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(within(region).getByText('Dredging')).toBeInTheDocument();
    expect(within(region).getByRole('img', { name: 'Tide height' })).toHaveTextContent('Next high water 4.4 m at 1 Mar 06:30');
    expect(within(screen.getByRole('list', { name: 'Waiting' })).getByRole('button', { name: /Tern.*Priority 2/ })).toBeInTheDocument();
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByRole('button', { name: /Skua.*Priority 4/ })).toBeInTheDocument();
  });

  it('says so when nothing is waiting, and offers no day plan', async () => {
    new FakeApi(harbour([]));

    open('?from=2027-03-01T00:00:00Z');
    await chart();

    expect(screen.getAllByText('Nothing here')).toHaveLength(2);
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('moves by a day at a time', async () => {
    const api = new FakeApi(harbour([]));
    const user = open('?from=2027-03-01T00:00:00Z');
    await chart();

    await user.click(screen.getByRole('button', { name: 'Later' }));

    await waitFor(() => {
      expect(api.reads.at(-1)).toContain('from=2027-03-02T00%3A00%3A00.000Z');
    });
    expect(window.location.search).toContain('from=2027-03-02');
  });

  it('can be loaded again after a failure', async () => {
    const api = new FakeApi(harbour([]));
    api.onBoard = () => [500, {}];
    const user = open('?from=2027-03-01T00:00:00Z');

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
    api.onBoard = () => [200, api.board];
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await chart()).toBeInTheDocument();
  });
});
