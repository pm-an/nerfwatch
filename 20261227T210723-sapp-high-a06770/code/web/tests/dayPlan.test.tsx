import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, fakeApi, harbour, saves, type Fake } from './fakeHarbour';
import { chart, renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const stay = (callId: string, arrival: string) => ({ callId, berth: 'B', arrival, expectedRevision: 1 });

function dayPlanApi(changes: Partial<Fake> = {}) {
  return fakeApi({
    board: harbour([call('tern', 'Tern'), call('skua', 'Skua'), call('auk', 'Auk')]),
    proposal: {
      stays: [stay('tern', '2027-03-01T16:45:00Z'), stay('skua', '2027-03-01T05:00:00Z')],
      leftOut: ['auk'],
      cost: 1,
    },
    ...changes,
  });
}

async function propose() {
  const { user } = renderBoard();
  await chart();
  await user.click(screen.getByRole('button', { name: 'Plan the day' }));
  return { user, region: await screen.findByRole('region', { name: 'Day plan' }) };
}

describe('the day plan', () => {
  it('previews the stays in order of arrival and what is left out', async () => {
    dayPlanApi();

    const { region } = await propose();

    const proposed = within(within(region).getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(proposed.map((item) => item.textContent)).toEqual([
      'Skua, berth B, 1 Mar 05:00',
      'Tern, berth B, 1 Mar 16:45',
    ]);
    expect(within(region).getByRole('list', { name: 'Left out' })).toHaveTextContent('Auk');
    const drawn = await chart();
    expect(within(drawn).getByText('Skua')).toBeInTheDocument();
    expect(within(drawn).queryByRole('button', { name: /Skua/ })).not.toBeInTheDocument();
  });

  it('saves the whole proposal and closes', async () => {
    const fake = dayPlanApi();
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
    expect(saves(fake)).toMatchObject([{ url: '/api/day-plan', body: { stays: fake.proposal.stays } }]);
  });

  it('sends nothing when discarded', async () => {
    const fake = dayPlanApi();
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Discard' }));

    await waitFor(() => {
      expect(region).not.toBeInTheDocument();
    });
    expect(saves(fake)).toHaveLength(0);
  });

  it.each([409, 422])('asks for a new plan when the harbour changed (%i)', async (status) => {
    dayPlanApi({ saves: [{ status, body: {} }] });
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(region).not.toBeInTheDocument();
  });

  it('keeps the proposal when accepting fails otherwise', async () => {
    dayPlanApi({ saves: [{ status: 500, body: {} }] });
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(region).toBeInTheDocument();
  });

  it('cannot accept a proposal without stays', async () => {
    dayPlanApi({ proposal: { stays: [], leftOut: ['auk'], cost: 1 } });

    const { region } = await propose();

    expect(within(region).getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });
});
