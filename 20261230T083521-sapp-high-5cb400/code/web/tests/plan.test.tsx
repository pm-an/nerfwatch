import { cleanup, screen, within } from '@testing-library/react';
import type { UserEvent } from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { call, FakeHarbour } from './fakeHarbour';
import { renderBoard } from './renderBoard';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
  harbour.calls = [call('Gannet')];
  harbour.install();
});

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

async function choose(): Promise<{ user: UserEvent; panel: HTMLElement }> {
  const user = renderBoard();
  await user.click(await screen.findByRole('button', { name: /Gannet/ }));
  return { user, panel: await screen.findByRole('region', { name: 'Plan Gannet' }) };
}

async function saveTyped(user: UserEvent, panel: HTMLElement, arrival: string) {
  const field = within(panel).getByRole('textbox', { name: 'Arrival (UTC)' });
  await user.clear(field);
  await user.type(field, arrival);
  await user.click(within(panel).getByRole('button', { name: 'Save plan' }));
}

describe('planning a call', () => {
  it('puts the call in the address and accepts the suggestion', async () => {
    const { user, panel } = await choose();
    expect(window.location.search).toContain('call=gannet');
    expect(await within(panel).findByText('Berth A, 1 Mar 09:00')).toBeInTheDocument();

    await user.click(within(panel).getByRole('button', { name: 'Accept suggestion' }));

    expect(await screen.findByRole('button', { name: 'Gannet, berth A, 1 Mar 09:00' })).toBeInTheDocument();
    expect(harbour.saves()[0]?.body).toEqual({ berth: 'A', arrival: '2027-03-01T09:00:00Z', expectedRevision: 1 });
  });

  it('opens the same state from a link', async () => {
    renderBoard('/?call=gannet');

    expect(await screen.findByRole('region', { name: 'Plan Gannet' })).toBeInTheDocument();
  });

  it('says when no slot fits and offers none to accept', async () => {
    harbour.slot = null;
    const { panel } = await choose();

    expect(await within(panel).findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(within(panel).queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('saves a typed berth and time', async () => {
    const { user, panel } = await choose();

    await user.selectOptions(within(panel).getByRole('combobox', { name: 'Berth' }), 'B');
    await saveTyped(user, panel, '2027-03-01 16:45');

    expect(await screen.findByRole('button', { name: 'Gannet, berth B, 1 Mar 16:45' })).toBeInTheDocument();
  });

  it('keeps the focused bar in place when the preview joins the chart', async () => {
    harbour.calls = [call('Gannet', { status: 'Planned', plannedBerth: 'A', plannedArrival: '2027-03-01T16:45:00Z' })];
    harbour.slot = { berth: 'A', arrival: '2027-03-01T09:00:00Z' };
    const user = renderBoard('/?from=2027-03-01T00:00:00Z');
    const bar = await screen.findByRole('button', { name: 'Gannet, berth A, 1 Mar 16:45' });

    await user.click(bar);
    const panel = await screen.findByRole('region', { name: 'Plan Gannet' });
    await within(panel).findByText('Berth A, 1 Mar 09:00');
    await user.click(within(panel).getByRole('button', { name: 'Close' }));

    expect(bar).toBeInTheDocument();
    expect(bar).toHaveFocus();
  });

  it('sends nothing for a time in another format', async () => {
    const { user, panel } = await choose();

    await saveTyped(user, panel, '1 March at five');

    expect(within(panel).getByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
    expect(harbour.saves()).toHaveLength(0);
  });

  it('names every broken rule and keeps what was entered', async () => {
    harbour.refuse = { status: 422, violations: ['channel.depth', 'berth.occupied'] };
    const { user, panel } = await choose();

    await saveTyped(user, panel, '2027-03-01 12:00');

    const alert = await within(panel).findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(within(panel).getByRole('textbox')).toHaveValue('2027-03-01 12:00');
  });

  it('loads the new state after a conflict, so that saving again works', async () => {
    harbour.refuse = { status: 409 };
    const { user, panel } = await choose();

    await saveTyped(user, panel, '2027-03-01 16:45');
    expect(await within(panel).findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    await user.click(within(panel).getByRole('button', { name: 'Save plan' }));

    expect(await screen.findByRole('button', { name: 'Gannet, berth A, 1 Mar 16:45' })).toBeInTheDocument();
    expect(harbour.saves()[1]?.body).toMatchObject({ expectedRevision: 2 });
  });

  it('says that other failures did not save the plan', async () => {
    harbour.refuse = { status: 500 };
    const { user, panel } = await choose();

    await saveTyped(user, panel, '2027-03-01 16:45');

    expect(await within(panel).findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(within(panel).getByRole('textbox')).toHaveValue('2027-03-01 16:45');
  });
});
