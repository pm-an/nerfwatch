import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { call, FakeHarbour, open } from './harbour';

function busyHarbour(): FakeHarbour {
  const harbour = new FakeHarbour();
  harbour.calls = [call('tern', 'Tern'), call('skua', 'Skua'), call('auk', 'Auk')];
  harbour.dayPlan = {
    stays: [
      { callId: 'skua', berth: 'A', arrival: '2027-03-01T18:00:00Z', expectedRevision: 1 },
      { callId: 'tern', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
    ],
    leftOut: ['auk'],
    cost: 4800,
  };
  return harbour;
}

async function propose(harbour: FakeHarbour) {
  const user = await open(harbour);
  const button = await screen.findByRole('button', { name: 'Plan the day' });
  await waitFor(() => {
    expect(button).toBeEnabled();
  });
  await user.click(button);
  return { user, region: await screen.findByRole('region', { name: 'Day plan' }) };
}

const entries = (region: HTMLElement, name: string) =>
  within(within(region).getByRole('list', { name }))
    .getAllByRole('listitem')
    .map((item) => item.textContent);

describe('planning the day', () => {
  it('shows the proposal in order of arrival, also in the chart, without saving', async () => {
    const harbour = busyHarbour();
    const { region } = await propose(harbour);

    expect(entries(region, 'Proposed stays')).toEqual(['Tern, berth B, 1 Mar 16:45', 'Skua, berth A, 1 Mar 18:00']);
    expect(entries(region, 'Left out')).toEqual(['Auk']);
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Skua (proposed)')).toBeInTheDocument();
    expect(within(chart).queryByRole('button', { name: /Skua/ })).not.toBeInTheDocument();
    expect(harbour.saves).toEqual([]);
  });

  it('saves the whole proposal and shows the new stays', async () => {
    const harbour = busyHarbour();
    const { user, region } = await propose(harbour);

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('button', { name: 'Skua, berth A, 1 Mar 18:00' })).toBeInTheDocument();
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
    expect(harbour.saves).toHaveLength(1);
    expect(harbour.saves[0]?.body).toMatchObject({ stays: [{ callId: 'tern' }, { callId: 'skua' }] });
  });

  it('sends nothing when discarded', async () => {
    const harbour = busyHarbour();
    const { user, region } = await propose(harbour);

    await user.click(within(region).getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(harbour.saves).toEqual([]);
  });

  it.each([409, 422])('drops a proposal that the harbour has overtaken (%i)', async (status) => {
    const harbour = busyHarbour();
    harbour.failures.set('PUT /api/day-plan', { status, body: {} });
    const { user, region } = await propose(harbour);

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

  it('keeps the proposal after another failure', async () => {
    const harbour = busyHarbour();
    harbour.failures.set('PUT /api/day-plan', { status: 500, body: {} });
    const { user, region } = await propose(harbour);

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeInTheDocument();
  });

  it('cannot accept a proposal without stays', async () => {
    const harbour = busyHarbour();
    harbour.dayPlan = { stays: [], leftOut: ['tern', 'skua', 'auk'], cost: 12960 };
    const { region } = await propose(harbour);

    expect(within(region).getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });

  it('has nothing to plan when both lists are empty', async () => {
    const harbour = new FakeHarbour();
    harbour.calls = [];
    await open(harbour);

    await screen.findByRole('region', { name: 'Harbour chart' });
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});
