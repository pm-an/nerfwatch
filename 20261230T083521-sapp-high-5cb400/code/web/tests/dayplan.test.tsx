import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { call, FakeHarbour } from './fakeHarbour';
import { renderBoard } from './renderBoard';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
  harbour.calls = [call('Gannet'), call('Skua', { status: 'NeedsReplan' }), call('Whale')];
  harbour.proposal = {
    stays: [
      { callId: 'skua', berth: 'B', arrival: '2027-03-01T17:00:00Z', expectedRevision: 1 },
      { callId: 'gannet', berth: 'A', arrival: '2027-03-01T08:00:00Z', expectedRevision: 1 },
    ],
    leftOut: ['whale'],
    cost: 100,
  };
  harbour.install();
});

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

async function propose() {
  const user = renderBoard();
  await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  return { user, region: await screen.findByRole('region', { name: 'Day plan' }) };
}

const entries = (region: HTMLElement, list: string) =>
  within(within(region).getByRole('list', { name: list }))
    .getAllByRole('listitem')
    .map((item) => item.textContent);

describe('the day plan', () => {
  it('previews the stays in order of arrival and the ships left out', async () => {
    const { region } = await propose();

    expect(entries(region, 'Proposed stays')).toEqual(['Gannet, berth A, 1 Mar 08:00', 'Skua, berth B, 1 Mar 17:00']);
    expect(entries(region, 'Left out')).toEqual(['Whale']);
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Skua')).toBeInTheDocument();
    expect(within(chart).queryByRole('button', { name: /Skua/ })).not.toBeInTheDocument();
    expect(harbour.saves()).toHaveLength(0);
  });

  it('saves the whole proposal when accepted', async () => {
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('button', { name: 'Skua, berth B, 1 Mar 17:00' })).toBeInTheDocument();
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
    expect(harbour.saves()).toHaveLength(1);
    expect((harbour.saves()[0]?.body as { stays: unknown[] }).stays).toHaveLength(2);
  });

  it('sends nothing when discarded', async () => {
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(harbour.saves()).toHaveLength(0);
  });

  it.each([409, 422])('closes and asks to plan again after a %i', async (status) => {
    harbour.refuse = { status };
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

  it('keeps the proposal when saving fails otherwise', async () => {
    harbour.refuse = { status: 500 };
    const { user, region } = await propose();

    await user.click(within(region).getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(region).toBeInTheDocument();
  });

  it('cannot be asked for when no ship waits', async () => {
    harbour.calls = [];
    renderBoard('/?from=2027-03-01T00:00:00Z');

    await screen.findByRole('region', { name: 'Harbour chart' });

    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});
