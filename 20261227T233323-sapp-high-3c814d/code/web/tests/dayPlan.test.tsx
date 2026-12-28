import { cleanup, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, fakeApi, harbour, open, type Route } from './fakeHarbour';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const stays = [
  { callId: 'late', berth: 'A', arrival: '2027-03-01T18:00:00Z', expectedRevision: 1 },
  { callId: 'early', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
];
const calls = [call('late', 'Skua'), call('early', 'Tern'), call('out', 'Giant')];
const proposal: Route = () => ({ body: { stays, leftOut: ['out'], cost: 9000 } });

async function openBoard(save: Route, propose: Route = proposal) {
  const sent = fakeApi({
    'GET /api/board': () => ({ body: harbour(calls) }),
    'GET /api/day-plan': propose,
    'PUT /api/day-plan': save,
  });
  await open('/?from=2027-03-01T00:00:00Z');
  return { saves: () => sent.filter((entry) => entry.request.startsWith('PUT')).map((entry) => entry.body) };
}

async function plan() {
  await userEvent.click(await screen.findByRole('button', { name: 'Plan the day' }));
  return screen.findByRole('region', { name: 'Day plan' });
}

describe('planning the day', () => {
  it('shows the proposal in order of arrival, also in the chart but not as buttons', async () => {
    await openBoard(() => ({}));

    const region = await plan();

    const proposed = within(within(region).getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(proposed.map((item) => item.textContent)).toEqual(['Tern, berth B, 1 Mar 16:45', 'Skua, berth A, 1 Mar 18:00']);
    expect(within(region).getByRole('list', { name: 'Left out' })).toHaveTextContent('Giant');
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByRole('img', { name: 'Proposed: Tern, berth B, 1 Mar 16:45' })).toHaveTextContent('Tern');
    expect(within(chart).queryByRole('button')).not.toBeInTheDocument();
  });

  it('saves the whole proposal and closes it', async () => {
    const { saves } = await openBoard(() => ({ body: { calls: [] } }));

    await plan();
    await userEvent.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(saves()).toEqual([{ stays }]);
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

  it('sends nothing when discarded', async () => {
    const { saves } = await openBoard(() => ({}));

    await plan();
    await userEvent.click(screen.getByRole('button', { name: 'Discard' }));

    expect(saves()).toEqual([]);
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

  it.each([409, 422])('closes the proposal when the harbour changed (%i)', async (status) => {
    await openBoard(() => ({ status }));

    await plan();
    await userEvent.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

  it('keeps the proposal when saving fails otherwise', async () => {
    await openBoard(() => ({ status: 500 }));

    await plan();
    await userEvent.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeInTheDocument();
  });

  it('says it is planning, and says when that fails', async () => {
    let answer: (value: { status: number }) => void = () => undefined;
    await openBoard(
      () => ({}),
      () => new Promise((resolve) => (answer = resolve)),
    );

    await userEvent.click(await screen.findByRole('button', { name: 'Plan the day' }));
    expect(screen.getByRole('status')).toHaveTextContent('Planning the day');
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
    answer({ status: 500 });

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  });
});
