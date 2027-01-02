import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, harbourWith, openBoard, type Harbour } from './harbour';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

async function choose(changes: Partial<Harbour> = {}) {
  const harbour = harbourWith({ calls: [call('w', 'Aurora')], ...changes });
  const page = openBoard('/?from=2027-03-01T00:00:00Z');
  await page.user.click(await screen.findByRole('button', { name: /Aurora/ }));
  const panel = within(await screen.findByRole('region', { name: 'Plan Aurora' }));
  return { harbour, page, panel };
}

describe('planning a call', () => {
  it('puts the choice in the URL and previews the suggestion', async () => {
    const { page, panel } = await choose();

    expect(page.search().get('call')).toBe('w');
    expect(await panel.findByText('Berth B, 1 Mar 16:45')).toBeInTheDocument();
    expect(within(await page.chart()).getByText('Aurora')).toBeInTheDocument();
  });

  it('opens the same state from a link', async () => {
    harbourWith({ calls: [call('w', 'Aurora')] });
    openBoard('/?from=2027-03-01T00:00:00Z&call=w');

    expect(await screen.findByRole('region', { name: 'Plan Aurora' })).toBeInTheDocument();
  });

  it('has no accept button without a slot', async () => {
    const { panel } = await choose({ suggestion: { slot: null } });

    expect(await panel.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(panel.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('accepts the suggestion and shows the new stay', async () => {
    const { harbour, page, panel } = await choose();

    await page.user.click(await panel.findByRole('button', { name: 'Accept suggestion' }));

    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(harbour.saves).toEqual([{ path: '/api/calls/w/plan', body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 } }]);
  });

  it('shows the saved state of a call that moved out of the period', async () => {
    const { harbour, page, panel } = await choose();
    await page.user.type(panel.getByRole('textbox', { name: 'Arrival (UTC)' }), '2027-03-09 10:00');
    // The real board no longer holds a call planned outside the period.
    harbour.onSave = () => { harbour.calls = []; };

    await page.user.click(panel.getByRole('button', { name: 'Save plan' }));

    expect(await panel.findByText('Now planned: berth A from 9 Mar 10:00')).toBeInTheDocument();
  });

  it('sends nothing for a time in the wrong format', async () => {
    const { harbour, page, panel } = await choose();

    await page.user.type(panel.getByRole('textbox', { name: 'Arrival (UTC)' }), '2027-02-30 10:00');
    await page.user.click(panel.getByRole('button', { name: 'Save plan' }));

    expect(panel.getByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
    expect(harbour.saves).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const violations = ['channel.depth', 'berth.depth'];
    const { page, panel } = await choose({ refusals: [{ status: 422, body: { violations } }] });

    await page.user.selectOptions(panel.getByRole('combobox', { name: 'Berth' }), 'B');
    await page.user.type(panel.getByRole('textbox', { name: 'Arrival (UTC)' }), '2027-03-01 11:00');
    await page.user.click(panel.getByRole('button', { name: 'Save plan' }));

    const alert = await panel.findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is too shallow during the stay.');
    expect(panel.getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 11:00');
    expect(panel.getByRole('combobox', { name: 'Berth' })).toHaveValue('B');
  });

  it('tells of a change by someone else and then saves against the new state', async () => {
    const { harbour, page, panel } = await choose({ refusals: [{ status: 409, body: {} }] });
    await page.user.type(panel.getByRole('textbox', { name: 'Arrival (UTC)' }), '2027-03-01 17:00');
    harbour.calls = [call('w', 'Aurora', { revision: 4 })];

    await page.user.click(panel.getByRole('button', { name: 'Save plan' }));
    expect(await panel.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    await waitFor(() => { expect(panel.getByRole('button', { name: 'Save plan' })).toBeEnabled(); });
    await page.user.click(panel.getByRole('button', { name: 'Save plan' }));

    await waitFor(() => { expect(harbour.saves).toHaveLength(2); });
    expect(harbour.saves[1]?.body).toMatchObject({ expectedRevision: 4, arrival: '2027-03-01T17:00:00.000Z' });
  });

  it('says so when a save fails for another reason', async () => {
    const { page, panel } = await choose({ refusals: [{ status: 500, body: {} }] });

    await page.user.click(await panel.findByRole('button', { name: 'Accept suggestion' }));

    expect(await panel.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
  });
});
