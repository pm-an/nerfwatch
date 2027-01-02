import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { aCall, aPlannedCall, FakeHarbour, held, openBoard, problem } from './harbour';

const address = '/?from=2027-03-01T00:00:00Z';
const stays = [
  { callId: 'kittiwake', berth: 'A', arrival: '2027-03-01T20:00:00Z', expectedRevision: 5 },
  { callId: 'aurora', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
];

function busyHarbour() {
  const harbour = new FakeHarbour({
    calls: [aCall(), aCall({ id: 'kittiwake', vesselName: 'Kittiwake', status: 'NeedsReplan', revision: 5 }), aCall({ id: 'giant', vesselName: 'Giant' })],
  });
  harbour.dayPlan = { stays, leftOut: ['giant'], cost: 1 };
  return harbour;
}

async function propose(harbour: FakeHarbour) {
  const user = openBoard(harbour, address);
  await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  return { user, region: within(await screen.findByRole('region', { name: 'Day plan' })) };
}

describe('asking for a day plan', () => {
  it('is not possible when every ship has a place', async () => {
    openBoard(new FakeHarbour({ calls: [aPlannedCall()] }), address);
    await screen.findByRole('region', { name: 'Harbour chart' });

    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('is announced until the answer comes', async () => {
    const harbour = busyHarbour();
    const { released, release } = held();
    harbour.intercept = ({ path }) => (path === '/api/day-plan' ? released : undefined);
    const user = openBoard(harbour, address);
    await user.click(await screen.findByRole('button', { name: 'Plan the day' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
    release();
    await screen.findByRole('region', { name: 'Day plan' });
    expect(screen.queryByText('Planning the day')).not.toBeInTheDocument();
  });

  it('shows the stays in order of arrival, the ships left out, and bars that are no buttons', async () => {
    const { region } = await propose(busyHarbour());

    const proposed = within(region.getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(proposed.map((item) => item.textContent)).toEqual(['Aurora, berth B, 1 Mar 16:45', 'Kittiwake, berth A, 1 Mar 20:00']);
    expect(region.getByRole('list', { name: 'Left out' })).toHaveTextContent('Giant');
    const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
    expect(chart.getByText('Kittiwake')).toBeVisible();
    expect(chart.queryByRole('button')).not.toBeInTheDocument();
  });

  it('names a ship that came in after the board was loaded', async () => {
    const harbour = busyHarbour();
    const everyone = harbour.board;
    harbour.board = { ...everyone, calls: everyone.calls.slice(0, 1) };
    harbour.intercept = ({ path }) => {
      if (path === '/api/day-plan') {
        harbour.board = everyone;
      }

      return undefined;
    };

    expect((await propose(harbour)).region.getByText('Kittiwake, berth A, 1 Mar 20:00')).toBeVisible();
  });

  it('cannot be accepted without a stay', async () => {
    const harbour = busyHarbour();
    harbour.dayPlan = { stays: [], leftOut: ['giant'], cost: 1 };

    expect((await propose(harbour)).region.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });

  it('keeps the proposal on the screen when asking again fails', async () => {
    const harbour = busyHarbour();
    const { user } = await propose(harbour);
    harbour.intercept = ({ path }) => (path === '/api/day-plan' ? problem(500) : undefined);
    await user.click(screen.getByRole('button', { name: 'Plan the day' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeVisible();
  });
});

describe('answering a day plan', () => {
  it('saves the whole proposal and shows the new stays', async () => {
    const harbour = busyHarbour();
    const { user, region } = await propose(harbour);
    harbour.board = { ...harbour.board, calls: [aPlannedCall({ id: 'aurora', vesselName: 'Aurora' })] };
    await user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
    expect(harbour.sent('PUT', '/api/day-plan').map(({ body }) => body)).toEqual([{ stays }]);
  });

  it('sends nothing when it is discarded', async () => {
    const harbour = busyHarbour();
    const { user, region } = await propose(harbour);
    await user.click(region.getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(harbour.sent('PUT', '/api/day-plan')).toHaveLength(0);
  });

  it.each([409, 422])('closes the proposal and loads the board again after a %i', async (status) => {
    const harbour = busyHarbour();
    const { user, region } = await propose(harbour);
    const loads = harbour.sent('GET', '/api/board').length;
    harbour.intercept = ({ method }) => (method === 'PUT' ? problem(status, ['channel.busy']) : undefined);
    await user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    await waitFor(() => {
      expect(harbour.sent('GET', '/api/board').length).toBeGreaterThan(loads);
    });
  });

  it('keeps the proposal after any other failure', async () => {
    const harbour = busyHarbour();
    const { user, region } = await propose(harbour);
    harbour.intercept = ({ method }) => (method === 'PUT' ? problem(500) : undefined);
    await user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    await waitFor(() => {
      expect(region.getByRole('button', { name: 'Accept plan' })).toBeEnabled();
    });
  });

  it('holds back every other save while it is being saved', async () => {
    const harbour = busyHarbour();
    const { user, region } = await propose(harbour);
    await user.click(screen.getByRole('button', { name: /^Aurora/ }));
    const plan = within(await screen.findByRole('region', { name: 'Plan Aurora' }));
    await plan.findByRole('button', { name: 'Accept suggestion' });
    const { released, release } = held();
    harbour.intercept = ({ method }) => (method === 'PUT' ? released : undefined);
    await user.dblClick(region.getByRole('button', { name: 'Accept plan' }));

    expect(plan.getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
    expect(plan.getByRole('button', { name: 'Save plan' })).toBeDisabled();
    expect(harbour.sent('PUT', '/api/day-plan')).toHaveLength(1);
    release();
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
  });
});
