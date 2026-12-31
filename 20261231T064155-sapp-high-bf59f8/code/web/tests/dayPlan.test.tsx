import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { call, FakeApi, openBoard } from './fakeApi';

const stays = [
  { callId: '1', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
  { callId: '2', berth: 'A', arrival: '2027-03-01T05:00:00Z', expectedRevision: 1 },
];

async function propose() {
  const api = new FakeApi([call('1', 'Puffin'), call('2', 'Skua'), call('3', 'Leviathan')]);
  api.on('GET /api/day-plan', { body: { stays, leftOut: ['3'], cost: 100 } });
  const { user } = openBoard();
  await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  const region = await screen.findByRole('region', { name: 'Day plan' });
  return { api, user, region, accept: within(region).getByRole('button', { name: 'Accept plan' }) };
}

describe('the day plan', () => {
  it('previews the proposal by arrival, names what is left out and saves it as a whole', async () => {
    const { api, user, region, accept } = await propose();
    api.on('PUT /api/day-plan', { body: { calls: [] } });

    const proposed = within(region).getByRole('list', { name: 'Proposed stays' });
    expect(within(proposed).getAllByRole('listitem').map((item) => item.textContent)).toEqual([
      'Skua, berth A, 1 Mar 05:00',
      'Puffin, berth B, 1 Mar 16:45',
    ]);
    expect(within(region).getByRole('list', { name: 'Left out' })).toHaveTextContent('Leviathan');
    expect(within(screen.getByRole('region', { name: 'Harbour chart' })).getAllByText('Proposed stay')).toHaveLength(2);
    await user.click(accept);

    await waitFor(() => {
      expect(region).not.toBeInTheDocument();
    });
    expect(api.writes()).toEqual([{ method: 'PUT', url: '/api/day-plan', body: { stays } }]);
  });

  it('closes and says so when the harbour has changed', async () => {
    const { api, user, region, accept } = await propose();
    api.on('PUT /api/day-plan', { status: 409 });

    await user.click(accept);

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(region).not.toBeInTheDocument();
  });

  it('keeps the proposal when saving fails otherwise', async () => {
    const { api, user, region, accept } = await propose();
    api.on('PUT /api/day-plan', { status: 500 });

    await user.click(accept);

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(region).toBeInTheDocument();
  });

  it('is discarded without sending anything', async () => {
    const { api, user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Discard' }));

    expect(region).not.toBeInTheDocument();
    expect(api.writes()).toEqual([]);
  });
});
