import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { FakeHarbour, makeCall } from './fakeHarbour';
import { openBoard } from './openBoard';

const address = '/?from=2027-03-01T00:00:00Z';
const stays = [
  { callId: 'b', berth: 'A', arrival: '2027-03-01T20:00:00Z', expectedRevision: 1 },
  { callId: 'a', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
];

/** Asks for a plan while a third call has come in that the page does not know yet. */
async function openProposal() {
  const harbour = new FakeHarbour([makeCall('a', 'Aurora'), makeCall('b', 'Borealis')]);
  harbour.dayPlan = { stays, leftOut: ['c'], cost: 1 };
  const user = openBoard(address);
  await screen.findByRole('button', { name: /Aurora/ });
  harbour.board = { ...harbour.board, calls: [...harbour.board.calls, makeCall('c', 'Leviathan')] };
  await user.click(screen.getByRole('button', { name: 'Plan the day' }));
  await screen.findByRole('region', { name: 'Day plan' });
  return { harbour, user };
}

describe('day plan', () => {
  it('is not offered when nothing waits', async () => {
    new FakeHarbour();
    openBoard(address);
    await screen.findByRole('region', { name: 'Harbour chart' });

    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('says that it is planning until the answer comes', async () => {
    const harbour = new FakeHarbour([makeCall('a', 'Aurora')]);
    const finish = harbour.holdOnce('GET /api/day-plan');
    const user = openBoard(address);
    await screen.findByRole('button', { name: /Aurora/ });

    await user.click(screen.getByRole('button', { name: 'Plan the day' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
    finish({ status: 200, body: { stays: [], leftOut: ['a'], cost: 4320 } });
    await screen.findByRole('region', { name: 'Day plan' });
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });

  it('lists the stays by arrival and names calls that came in meanwhile', async () => {
    await openProposal();

    const proposed = within(screen.getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(proposed.map((item) => item.textContent)).toEqual(['Aurora, berth B, 1 Mar 16:45', 'Borealis, berth A, 1 Mar 20:00']);
    expect(screen.getByRole('list', { name: 'Left out' })).toHaveTextContent('Leviathan');
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Borealis')).toBeInTheDocument();
    expect(within(chart).queryByRole('button', { name: /Borealis/ })).not.toBeInTheDocument();
  });

  it('saves the whole proposal and shows the new stays', async () => {
    const { harbour, user } = await openProposal();

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('button', { name: 'Borealis, berth A, 1 Mar 20:00' })).toBeInTheDocument();
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
    expect(harbour.sent('PUT')).toMatchObject([{ path: '/api/day-plan', body: { stays } }]);
  });

  it('sends nothing when it is discarded', async () => {
    const { harbour, user } = await openProposal();

    await user.click(screen.getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(harbour.sent('PUT')).toHaveLength(0);
    expect(screen.getByRole('button', { name: 'Plan the day' })).toHaveFocus();
  });

  it.each([409, 422])('closes and loads the new state when the harbour changed (%i)', async (status) => {
    const { harbour, user } = await openProposal();
    harbour.refuseOnce('PUT', status);
    harbour.change('a', { priority: 5 });

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Aurora.*Priority 5/ })).toBeInTheDocument();
  });

  it('keeps the proposal after another failure', async () => {
    const { harbour, user } = await openProposal();
    harbour.refuseOnce('PUT', 500);

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Accept plan' })).toBeEnabled();
    });
  });

  it('says when asking for a proposal failed', async () => {
    const harbour = new FakeHarbour([makeCall('a', 'Aurora')]);
    harbour.refuseOnce('GET /api/day-plan', 500);
    const user = openBoard(address);
    await screen.findByRole('button', { name: /Aurora/ });

    await user.click(screen.getByRole('button', { name: 'Plan the day' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  });
});
