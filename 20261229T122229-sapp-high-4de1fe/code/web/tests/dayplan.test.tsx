import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { call, FakeApi, harbour, open, planned } from './harbour';

const stay = (callId: string, arrival: string) => ({ callId, berth: 'A', arrival, expectedRevision: 1 });

function proposing() {
  const api = new FakeApi(harbour([call('1', 'Tern'), call('2', 'Skua'), call('3', 'Puffin')]));
  api.plan = { stays: [stay('2', '2027-03-01T18:00:00Z'), stay('1', '2027-03-01T05:00:00Z')], leftOut: ['3'], cost: 9120 };
  return api;
}

async function ask() {
  const user = open('?from=2027-03-01T00:00:00Z');
  await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  return { user, region: await screen.findByRole('region', { name: 'Day plan' }) };
}

describe('the day plan', () => {
  it('previews the stays in order of arrival and names the calls left out', async () => {
    proposing();

    const { region } = await ask();

    const proposed = within(region).getByRole('list', { name: 'Proposed stays' });
    expect(within(proposed).getAllByRole('listitem').map((item) => item.textContent)).toEqual([
      'Tern, berth A, 1 Mar 05:00',
      'Skua, berth A, 1 Mar 18:00',
    ]);
    expect(within(region).getByRole('list', { name: 'Left out' })).toHaveTextContent('Puffin');
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Skua')).toBeInTheDocument();
    expect(within(chart).queryByRole('button', { name: /Skua/ })).not.toBeInTheDocument();
  });

  it('saves the whole proposal, closes and shows the new stays', async () => {
    const api = proposing();
    api.onWrite = () => {
      api.board = harbour([planned('1', 'Tern', 'A', '2027-03-01T05:00:00Z')]);
      return [200, { calls: [] }];
    };
    const { user } = await ask();

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('button', { name: 'Tern, berth A, 1 Mar 05:00' })).toBeInTheDocument();
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(api.writes).toEqual([{ method: 'PUT', path: '/api/day-plan', body: { stays: api.plan.stays } }]);
  });

  it('sends nothing when discarded', async () => {
    const api = proposing();
    const { user } = await ask();

    await user.click(screen.getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(api.writes).toEqual([]);
  });

  it.each([409, 422])('asks for a new plan when the harbour changed (%i)', async (status) => {
    proposing().onWrite = () => [status, {}];
    const { user } = await ask();

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

  it('keeps the proposal when saving fails otherwise', async () => {
    proposing().onWrite = () => [500, {}];
    const { user } = await ask();

    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeInTheDocument();
  });

  it('cannot accept a proposal without stays', async () => {
    proposing().plan = { stays: [], leftOut: ['1', '2', '3'], cost: 25920 };

    await ask();

    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
    });
  });
});
