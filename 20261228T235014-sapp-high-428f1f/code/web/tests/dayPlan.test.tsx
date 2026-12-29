import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { aCall, borealis, FakeHarbour, openBoard } from './harbour';

const aurora = aCall();
const cyclone = aCall({
  id: 'c0000000-0000-0000-0000-000000000003',
  vesselName: 'Cyclone',
  status: 'NeedsReplan',
  revision: 3,
});
const stays = [
  { callId: cyclone.id, berth: 'C', arrival: '2027-03-01T18:45:00Z', expectedRevision: 3 },
  { callId: aurora.id, berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
];

function openHarbour() {
  const harbour = new FakeHarbour(aurora, cyclone, borealis);
  harbour.dayPlan = { stays, leftOut: [], cost: 100 };
  return harbour;
}

async function propose(harbour: FakeHarbour) {
  openBoard(harbour);
  await userEvent.click(await screen.findByRole('button', { name: 'Plan the day' }));
  return screen.findByRole('region', { name: 'Day plan' });
}

describe('the day plan', () => {
  it('can only be asked for while there are open calls', async () => {
    openBoard(new FakeHarbour(borealis));

    await screen.findByRole('region', { name: 'Harbour chart' });

    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('lists the proposed stays in order of arrival and draws them', async () => {
    const region = await propose(openHarbour());

    const entries = within(within(region).getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(entries.map((entry) => entry.textContent)).toEqual(['Aurora, berth B, 1 Mar 16:45', 'Cyclone, berth C, 1 Mar 18:45']);
    expect(within(region).queryByRole('list', { name: 'Left out' })).not.toBeInTheDocument();
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Cyclone')).toBeVisible();
    expect(within(chart).queryByRole('button', { name: /Cyclone/ })).not.toBeInTheDocument();
  });

  it('names the ships that are left out and can not be accepted without a stay', async () => {
    const harbour = openHarbour();
    harbour.dayPlan = { stays: [], leftOut: [aurora.id], cost: 12960 };

    const region = await propose(harbour);

    expect(within(within(region).getByRole('list', { name: 'Left out' })).getByText('Aurora')).toBeVisible();
    expect(within(region).getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });

  it('saves the whole proposal and closes', async () => {
    const harbour = openHarbour();
    const region = await propose(harbour);
    harbour.onSave = () => {
      harbour.board.calls = [
        { ...aurora, status: 'Planned', plannedBerth: 'B', plannedArrival: '2027-03-01T16:45:00Z', revision: 2 },
      ];
      return { status: 200, body: { calls: [] } };
    };

    await userEvent.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(harbour.saves).toEqual([{ method: 'PUT', path: '/api/day-plan', body: { stays } }]);
  });

  it('sends nothing when it is discarded', async () => {
    const harbour = openHarbour();
    const region = await propose(harbour);

    await userEvent.click(within(region).getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(harbour.saves).toHaveLength(0);
  });

  it.each([409, 422])('closes and loads the new state after a %i', async (status) => {
    const harbour = openHarbour();
    const region = await propose(harbour);
    harbour.onSave = () => {
      harbour.board.calls = [cyclone];
      return { status, body: { violations: ['channel.busy'] } };
    };

    await userEvent.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByText('The harbour changed. Plan the day again.')).toBeVisible();
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    await waitFor(() => {
      expect(screen.queryByRole('button', { name: /Aurora/ })).not.toBeInTheDocument();
    });
  });

  it('stays open after any other failure', async () => {
    const harbour = openHarbour();
    const region = await propose(harbour);
    harbour.onSave = () => ({ status: 500, body: null });

    await userEvent.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(region).toBeVisible();
  });

  it('says when no proposal comes', async () => {
    const harbour = openHarbour();
    harbour.dayPlanStatus = 500;
    openBoard(harbour);

    await userEvent.click(await screen.findByRole('button', { name: 'Plan the day' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  });
});
