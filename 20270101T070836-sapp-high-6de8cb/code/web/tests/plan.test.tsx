import { screen, waitFor, within } from '@testing-library/react';
import type { UserEvent } from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { FakeHarbour, open } from './harbour';

const PLAN_PATH = 'PUT /api/calls/tern/plan';

async function choose(harbour: FakeHarbour) {
  const user = await open(harbour);
  await user.click(await screen.findByRole('button', { name: /Tern.*Priority/ }));
  return { user, region: await screen.findByRole('region', { name: 'Plan Tern' }) };
}

async function enter(user: UserEvent, region: HTMLElement, arrival: string) {
  await user.selectOptions(within(region).getByRole('combobox', { name: 'Berth' }), 'A');
  await user.type(within(region).getByRole('textbox', { name: 'Arrival (UTC)' }), arrival);
  await user.click(within(region).getByRole('button', { name: 'Save plan' }));
}

describe('planning one call', () => {
  it('keeps the choice in the URL and opens the same from a link', async () => {
    await choose(new FakeHarbour());
    expect(new URLSearchParams(window.location.search).get('call')).toBe('tern');
  });

  it('opens the region from a link', async () => {
    await open(new FakeHarbour(), '/?call=tern');
    expect(await screen.findByRole('region', { name: 'Plan Tern' })).toBeInTheDocument();
  });

  it('previews the suggestion and saves it when accepted', async () => {
    const harbour = new FakeHarbour();
    const { user, region } = await choose(harbour);

    expect(await within(region).findByText('Berth B, 1 Mar 16:45')).toBeInTheDocument();
    expect(within(screen.getByRole('region', { name: 'Harbour chart' })).getByText('Tern (suggested)')).toBeInTheDocument();
    await user.click(within(region).getByRole('button', { name: 'Accept suggestion' }));

    expect(await screen.findByRole('button', { name: 'Tern, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(harbour.saves.map((save) => save.body)).toEqual([
      { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
    ]);
  });

  it('says when no slot fits', async () => {
    const harbour = new FakeHarbour();
    harbour.slot = null;
    const { region } = await choose(harbour);

    expect(await within(region).findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(within(region).queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('lists when the channel is deep enough for the ship', async () => {
    const { region } = await choose(new FakeHarbour());

    const windows = within(region).getByRole('list', { name: 'When the water lets this ship move' });
    expect(within(windows).getAllByRole('listitem')[0]).toHaveTextContent(/^1 Mar 0\d:\d\d to 1 Mar \d\d:\d\d$/);
  });

  it.each(['1 March 16:45', '2027-02-30 10:00', '2027-03-01 24:00'])('sends nothing for %s', async (text) => {
    const harbour = new FakeHarbour();
    const { user, region } = await choose(harbour);

    await enter(user, region, text);

    expect(within(region).getByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
    expect(harbour.saves).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const harbour = new FakeHarbour();
    harbour.failures.set(PLAN_PATH, { status: 422, body: { violations: ['channel.depth', 'berth.occupied'] } });
    const { user, region } = await choose(harbour);

    await enter(user, region, '2027-03-01 12:00');

    const alert = await within(region).findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(within(region).getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 12:00');
    expect(within(region).getByRole('combobox', { name: 'Berth' })).toHaveValue('A');
  });

  it('loads the new state after a conflict, so that saving again works', async () => {
    const harbour = new FakeHarbour();
    harbour.failures.set(PLAN_PATH, { status: 409, body: {} });
    const { user, region } = await choose(harbour);
    harbour.calls = harbour.calls.map((current) => ({ ...current, revision: 4 }));

    await enter(user, region, '2027-03-01 16:45');
    expect(await within(region).findByRole('alert')).toHaveTextContent(
      'Someone else changed this call. The latest state is shown.',
    );
    harbour.failures.clear();
    await user.click(within(region).getByRole('button', { name: 'Save plan' }));

    await waitFor(() => {
      expect(harbour.saves.at(-1)?.body).toMatchObject({ expectedRevision: 4 });
    });
    expect(await within(region).findByText('The plan is saved.')).toBeInTheDocument();
  });

  it('keeps the entry after another failure', async () => {
    const harbour = new FakeHarbour();
    harbour.failures.set(PLAN_PATH, { status: 500, body: {} });
    const { user, region } = await choose(harbour);

    await enter(user, region, '2027-03-01 16:45');

    expect(await within(region).findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(within(region).getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 16:45');
  });
});
