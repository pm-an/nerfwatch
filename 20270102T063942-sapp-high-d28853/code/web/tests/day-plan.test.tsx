import { cleanup, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, harbourWith, openBoard, type Harbour } from './harbour';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const dayPlan = {
  stays: [
    { callId: 'b', berth: 'A', arrival: '2027-03-02T05:00:00Z', expectedRevision: 1 },
    { callId: 'a', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
  ],
  leftOut: ['c'],
  cost: 100,
};

async function propose(changes: Partial<Harbour> = {}) {
  const harbour = harbourWith({ calls: [call('a', 'Aurora'), call('b', 'Borealis'), call('c', 'Comet')], dayPlan, ...changes });
  const page = openBoard('/?from=2027-03-01T00:00:00Z');
  await screen.findByRole('list', { name: 'Waiting' });
  await page.user.click(screen.getByRole('button', { name: 'Plan the day' }));
  const region = within(await screen.findByRole('region', { name: 'Day plan' }));
  return { harbour, page, region };
}

describe('planning the day', () => {
  it('previews the proposal in order of arrival, also in the chart', async () => {
    const { page, region } = await propose();

    const proposed = within(region.getByRole('list', { name: 'Proposed stays' }));
    expect(proposed.getAllByRole('listitem').map((item) => item.textContent)).toEqual([
      'Aurora, berth B, 1 Mar 16:45',
      'Borealis, berth A, 2 Mar 05:00',
    ]);
    expect(within(region.getByRole('list', { name: 'Left out' })).getByText('Comet')).toBeInTheDocument();
    const chart = within(await page.chart());
    expect(chart.getByText('Aurora')).toBeInTheDocument();
    expect(chart.queryByRole('button', { name: /Aurora/ })).not.toBeInTheDocument();
  });

  it('saves the whole proposal on accepting', async () => {
    const { harbour, page, region } = await propose();

    await page.user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('button', { name: 'Borealis, berth A, 2 Mar 05:00' })).toBeInTheDocument();
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(harbour.saves).toEqual([{ path: '/api/day-plan', body: { stays: dayPlan.stays } }]);
  });

  it('sends nothing on discarding', async () => {
    const { harbour, page, region } = await propose();

    await page.user.click(region.getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(harbour.saves).toEqual([]);
  });

  it.each([409, 422])('closes the proposal when the harbour changed (%i)', async (status) => {
    const { page, region } = await propose({ refusals: [{ status, body: {} }] });

    await page.user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

  it('keeps the proposal when saving fails', async () => {
    const { page, region } = await propose({ refusals: [{ status: 500, body: {} }] });

    await page.user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeInTheDocument();
  });

  it('cannot accept a proposal without a stay', async () => {
    const { region } = await propose({ dayPlan: { stays: [], leftOut: ['a', 'b', 'c'], cost: 0 } });

    expect(region.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });
});
