import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { aCall, aPlannedCall, FakeHarbour, held, openBoard, problem } from './harbour';

const chart = () => screen.findByRole('region', { name: 'Harbour chart' });

describe('the period', () => {
  const lastPeriod = (harbour: FakeHarbour) => {
    const query = harbour.sent('GET', '/api/board').at(-1)?.query;
    return [query?.get('from'), query?.get('to')];
  };

  it('starts at midnight before the first request of a call without a place, and stays there', async () => {
    const harbour = new FakeHarbour({
      calls: [aCall({ requestedArrival: '2027-03-02T10:00:00Z' }), aCall({ id: 'early', vesselName: 'Early', status: 'NeedsReplan', requestedArrival: '2027-03-01T23:59:00Z' })],
    });
    const user = openBoard(harbour);
    await chart();
    expect(lastPeriod(harbour)).toEqual(['2027-03-01T00:00:00Z', '2027-03-03T00:00:00Z']);

    const loads = harbour.sent('GET', '/api/board').length;
    harbour.board = { ...harbour.board, calls: [aCall({ requestedArrival: '2027-03-09T10:00:00Z' })] };
    await user.click(screen.getByRole('button', { name: /Aurora/ }));
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    await waitFor(() => {
      expect(harbour.sent('GET', '/api/board').length).toBeGreaterThan(loads);
    });
    expect(lastPeriod(harbour)).toEqual(['2027-03-01T00:00:00Z', '2027-03-03T00:00:00Z']);
  });

  it('starts today when every call has a place', async () => {
    vi.useFakeTimers({ toFake: ['Date'], now: new Date('2027-05-04T15:30:00Z') });
    const harbour = new FakeHarbour({ calls: [aPlannedCall()] });
    openBoard(harbour);
    await chart();

    expect(lastPeriod(harbour)).toEqual(['2027-05-04T00:00:00Z', '2027-05-06T00:00:00Z']);
  });

  it('follows the address and moves by a day', async () => {
    const harbour = new FakeHarbour();
    const user = openBoard(harbour, '/?from=2027-03-05T06:00:00Z');
    await chart();
    expect(lastPeriod(harbour)).toEqual(['2027-03-05T06:00:00Z', '2027-03-07T06:00:00Z']);

    for (const [name, from] of [
      ['Later', '2027-03-06T06:00:00Z'],
      ['Later', '2027-03-07T06:00:00Z'],
      ['Earlier', '2027-03-06T06:00:00Z'],
    ]) {
      await user.click(screen.getByRole('button', { name: name ?? '' }));
      await waitFor(() => {
        expect(new URLSearchParams(window.location.search).get('from')).toBe(from);
      });
    }
  });

  it('stays within the times that the API knows', async () => {
    const harbour = new FakeHarbour({ calls: [aCall({ requestedArrival: '9999-12-31T23:59:59Z' })] });
    openBoard(harbour);
    await chart();

    expect(lastPeriod(harbour)).toEqual(['9999-12-29T00:00:00Z', '9999-12-31T00:00:00Z']);
  });
});

describe('the chart', () => {
  it('names every planned stay, every closure and the next high water', async () => {
    const closure = { id: 'c', from: '2027-03-01T03:00:00Z', to: '2027-03-01T04:00:00Z', reason: 'Dredging' };
    openBoard(new FakeHarbour({ calls: [aPlannedCall()], closures: [closure] }), '/?from=2027-03-01T00:00:00Z');

    const region = within(await chart());
    expect(region.getByRole('button', { name: 'Tern, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(region.getByText('Dredging')).toBeVisible();
    expect(region.getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  });

  it('leaves out stays outside the period', async () => {
    openBoard(new FakeHarbour({ calls: [aPlannedCall()] }), '/?from=2027-03-10T00:00:00Z');

    expect(within(await chart()).queryByRole('button')).not.toBeInTheDocument();
  });
});

describe('the lists', () => {
  it('separate waiting calls from calls that lost their place', async () => {
    openBoard(new FakeHarbour({ calls: [aCall(), aCall({ id: 'lost', vesselName: 'Kittiwake', status: 'NeedsReplan', priority: 5 })] }));
    await chart();

    expect(within(screen.getByRole('list', { name: 'Waiting' })).getByRole('button')).toHaveAccessibleName(/Aurora.*Priority 3/);
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByRole('button')).toHaveAccessibleName(/Kittiwake.*Priority 5/);
  });

  it('say so when they are empty', async () => {
    openBoard(new FakeHarbour());
    await chart();

    expect(screen.getByRole('list', { name: 'Waiting' })).toHaveTextContent('Nothing here');
    expect(screen.getByRole('list', { name: 'Needs a new plan' })).toHaveTextContent('Nothing here');
  });
});

describe('loading', () => {
  it('is announced until the board is there', async () => {
    const harbour = new FakeHarbour();
    const { released, release } = held();
    harbour.intercept = () => released;
    openBoard(harbour);

    expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
    release();
    await chart();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it.each(['/', '/?from=2027-03-01T00:00:00Z'])('can be tried again after a failure at %s', async (address) => {
    const harbour = new FakeHarbour();
    harbour.intercept = () => problem(500);
    const user = openBoard(harbour, address);
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    harbour.intercept = () => undefined;
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    await chart();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
