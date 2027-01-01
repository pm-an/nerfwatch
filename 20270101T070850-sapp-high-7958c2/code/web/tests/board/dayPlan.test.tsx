import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import { aurora, FakeApi, harbour, json, later, ostara, pelican } from './fakeApi';
import { renderBoard } from './renderBoard';

const stays = [
  { callId: aurora.id, berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
  { callId: pelican.id, berth: 'A', arrival: '2027-03-01T14:00:00Z', expectedRevision: 2 },
];

describe('plan of the day', () => {
  let api: FakeApi;
  beforeEach(() => {
    api = new FakeApi();
    api.board = () => json({ ...harbour, calls: [aurora, ostara, pelican] });
    api.proposal = () => json({ stays, leftOut: [], cost: 1 });
  });

  const openProposal = async () => {
    const { user } = renderBoard(api);
    await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
    return { user, region: await screen.findByRole('region', { name: 'Day plan' }) };
  };

  it('lists the proposed stays by arrival and draws them without buttons', async () => {
    const { region } = await openProposal();

    const entries = within(within(region).getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(entries.map((entry) => entry.textContent)).toEqual(['Pelican, berth A, 1 Mar 14:00', 'Aurora, berth B, 1 Mar 16:45']);
    expect(within(region).queryByRole('list', { name: 'Left out' })).toBeNull();
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Pelican')).toBeVisible();
    expect(within(chart).getAllByRole('button')).toHaveLength(1);
  });

  it('knows the name of a ship that came after the board was loaded', async () => {
    api.board = () => json(harbour);
    const { user } = renderBoard(api);
    const button = await screen.findByRole('button', { name: 'Plan the day' });
    api.board = () => json({ ...harbour, calls: [aurora, pelican] });
    await user.click(button);

    expect(await screen.findByText('Pelican, berth A, 1 Mar 14:00')).toBeVisible();
  });

  it('shows that it is planning', async () => {
    api.proposal = later().answer;
    const { user } = renderBoard(api);
    await user.click(await screen.findByRole('button', { name: 'Plan the day' }));

    expect(screen.getByRole('status')).toHaveTextContent('Planning the day');
  });

  it('names the ships that are left out and has nothing to accept without stays', async () => {
    api.proposal = () => json({ stays: [], leftOut: [aurora.id, pelican.id], cost: 1 });
    const { region } = await openProposal();

    const leftOut = within(within(region).getByRole('list', { name: 'Left out' })).getAllByRole('listitem');
    expect(leftOut.map((entry) => entry.textContent)).toEqual(['Aurora', 'Pelican']);
    expect(within(region).getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });

  it('saves the whole proposal once and closes', async () => {
    const save = later();
    api.saveDayPlan = save.answer;
    const { user } = await openProposal();

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));
    expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
    save.resolve(json({ calls: [] }));

    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).toBeNull();
    });
    expect(api.saves).toEqual([{ method: 'PUT', path: '/api/day-plan', body: { stays } }]);
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('sends nothing when it is discarded', async () => {
    const { user } = await openProposal();

    await user.click(screen.getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).toBeNull();
    expect(api.saves).toEqual([]);
  });

  it.each([409, 422])('closes and loads the new state when the harbour changed (%s)', async (status) => {
    api.saveDayPlan = () => json({}, status);
    const { user } = await openProposal();
    api.board = () => json({ ...harbour, calls: [pelican] });

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByText('The harbour changed. Plan the day again.')).toHaveRole('alert');
    expect(screen.queryByRole('region', { name: 'Day plan' })).toBeNull();
    expect(screen.queryByRole('button', { name: /^Aurora/ })).toBeNull();
  });

  it('keeps the proposal when accepting fails for another reason', async () => {
    api.saveDayPlan = () => json({}, 500);
    const { user } = await openProposal();

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByText('The day plan failed. Try again.')).toHaveRole('alert');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeVisible();
  });

  it('keeps the earlier proposal when asking again fails', async () => {
    const { user } = await openProposal();
    api.proposal = () => json({}, 500);

    await user.click(screen.getByRole('button', { name: 'Plan the day' }));

    expect(await screen.findByText('The day plan failed. Try again.')).toHaveRole('alert');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeVisible();
  });
});
