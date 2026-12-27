import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { board, fakeHarbour, skua, tern, type Answer } from './fakeHarbour';
import { renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const gull = { ...tern, id: '33333333-3333-3333-3333-333333333333', vesselName: 'Gull' };
const whale = { ...tern, id: '44444444-4444-4444-4444-444444444444', vesselName: 'Whale' };

const proposal = {
  stays: [
    { callId: tern.id, berth: 'A', arrival: '2027-03-01T18:00:00Z', expectedRevision: 1 },
    { callId: gull.id, berth: 'B', arrival: '2027-03-01T16:00:00Z', expectedRevision: 1 },
  ],
  leftOut: [whale.id],
  cost: 100,
};

const routes = (save: () => Answer = () => ({ body: { calls: [] } })) => ({
  'GET /api/board': () => ({ body: board([tern, gull, whale, skua]) }),
  'GET /api/day-plan': () => ({ body: proposal }),
  'PUT /api/day-plan': save,
});

async function propose() {
  const { user } = renderBoard();
  await screen.findByRole('region', { name: 'Harbour chart' });
  await user.click(screen.getByRole('button', { name: 'Plan the day' }));
  return { user, region: await screen.findByRole('region', { name: 'Day plan' }) };
}

describe('the day plan', () => {
  it('says that it is planning', async () => {
    fakeHarbour({ 'GET /api/day-plan': () => new Promise(() => undefined) });
    const { user } = renderBoard();
    await screen.findByRole('region', { name: 'Harbour chart' });

    await user.click(screen.getByRole('button', { name: 'Plan the day' }));

    expect(screen.getByRole('status')).toHaveTextContent('Planning the day');
  });

  it('lists the stays by arrival and who is left out, and draws them without buttons', async () => {
    fakeHarbour(routes());

    const { region } = await propose();

    const entries = within(within(region).getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(entries.map((entry) => entry.textContent)).toEqual(['Gull, berth B, 1 Mar 16:00', 'Tern, berth A, 1 Mar 18:00']);
    expect(within(region).getByRole('list', { name: 'Left out' })).toHaveTextContent('Whale');
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Gull')).toBeInTheDocument();
    expect(within(chart).getAllByRole('button')).toHaveLength(1);
  });

  it('saves the whole proposal and closes it', async () => {
    const harbour = fakeHarbour(routes());
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    await waitFor(() => { expect(screen.queryByRole('region', { name: 'Day plan' })).toBeNull(); });
    expect(harbour.saves()[0]?.body).toEqual({ stays: [proposal.stays[1], proposal.stays[0]] });
  });

  it('sends nothing when discarded', async () => {
    const harbour = fakeHarbour(routes());
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).toBeNull();
    expect(harbour.saves()).toEqual([]);
  });

  it.each([409, 422])('closes the proposal when the harbour changed (%i)', async (status) => {
    fakeHarbour(routes(() => ({ status, body: { violations: ['harbour.closed'] } })));
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).toBeNull();
  });

  it('keeps the proposal when saving it fails otherwise', async () => {
    fakeHarbour(routes(() => ({ status: 500 })));
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeInTheDocument();
  });

  it('reports a proposal that could not be made', async () => {
    fakeHarbour({ 'GET /api/day-plan': () => ({ status: 500 }) });
    const { user } = renderBoard();
    await screen.findByRole('region', { name: 'Harbour chart' });

    await user.click(screen.getByRole('button', { name: 'Plan the day' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  });
});
