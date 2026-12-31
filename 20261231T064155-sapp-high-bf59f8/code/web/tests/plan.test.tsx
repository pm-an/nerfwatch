import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { call, FakeApi, openBoard } from './fakeApi';

const PLAN = 'PUT /api/calls/1/plan';

async function choosePuffin(api: FakeApi) {
  const opened = openBoard();
  await opened.user.click(await screen.findByRole('button', { name: /Puffin/ }));
  const panel = await screen.findByRole('region', { name: 'Plan Puffin' });
  await within(panel).findByText('Berth B, 1 Mar 16:45');
  return {
    ...opened,
    panel,
    save: async (arrival: string) => {
      await opened.user.selectOptions(within(panel).getByRole('combobox', { name: 'Berth' }), 'B');
      const field = within(panel).getByRole('textbox', { name: 'Arrival (UTC)' });
      await opened.user.clear(field);
      await opened.user.type(field, arrival);
      await opened.user.click(within(panel).getByRole('button', { name: 'Save plan' }));
    },
    saves: () => api.writes(),
  };
}

describe('planning one ship', () => {
  it('keeps the choice in the URL, previews the suggestion and accepts it', async () => {
    const api = new FakeApi([call('1', 'Puffin')]);
    api.on(PLAN, { body: call('1', 'Puffin') });
    const { panel, user, router, saves } = await choosePuffin(api);

    expect(router.state.location.search).toMatchObject({ call: '1' });
    expect(within(screen.getByRole('region', { name: 'Harbour chart' })).getByText('Proposed stay')).toBeInTheDocument();
    await user.click(within(panel).getByRole('button', { name: 'Accept suggestion' }));

    expect(saves()).toEqual([
      { method: 'PUT', url: '/api/calls/1/plan', body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 } },
    ]);
  });

  it('opens the same state from a link', async () => {
    const id = '7b0f3c1e-8d2a-4a57-9a51-0f2f3c5d9e10';
    new FakeApi([call(id, 'Puffin')]);

    openBoard(`/?call=${id}`);

    expect(await screen.findByRole('region', { name: 'Plan Puffin' })).toBeVisible();
  });

  it('sends nothing for a time in the wrong format', async () => {
    const api = new FakeApi([call('1', 'Puffin')]);
    const { panel, save, saves } = await choosePuffin(api);

    await save('2027-02-30 10:00');

    expect(within(panel).getByText('Use the format 2027-03-01 16:45')).toBeVisible();
    expect(saves()).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const api = new FakeApi([call('1', 'Puffin')]);
    api.on(PLAN, { status: 422, body: { violations: ['channel.depth', 'berth.depth'] } });
    const { panel, save } = await choosePuffin(api);

    await save('2027-03-01 12:00');

    const alert = await within(panel).findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is too shallow during the stay.');
    expect(within(panel).getByRole('textbox')).toHaveValue('2027-03-01 12:00');
  });

  it('loads the new state after a conflict, so that saving again works', async () => {
    const api = new FakeApi([call('1', 'Puffin')]);
    api.on(PLAN, { status: 409 }, { body: call('1', 'Puffin') });
    const { panel, user, save, saves } = await choosePuffin(api);
    api.calls = [call('1', 'Puffin', { revision: 4 })];

    await save('2027-03-01 16:45');

    expect(await within(panel).findByRole('alert')).toHaveTextContent(
      'Someone else changed this call. The latest state is shown.',
    );
    await user.click(within(panel).getByRole('button', { name: 'Save plan' }));
    expect(saves().at(-1)?.body).toMatchObject({ expectedRevision: 4 });
  });

  it('still tells the planner when someone else cancelled the call', async () => {
    const api = new FakeApi([call('1', 'Puffin')]);
    api.on(PLAN, { status: 409 });
    const { panel, save } = await choosePuffin(api);
    api.calls = [];

    await save('2027-03-01 16:45');

    expect(await within(panel).findByText('This ship is no longer on the board.')).toBeVisible();
    expect(within(panel).getByRole('alert')).toHaveTextContent('Someone else changed this call.');
    expect(within(panel).getByRole('button', { name: 'Save plan' })).toBeDisabled();
  });

  it('says that a save failed and keeps what was entered', async () => {
    const api = new FakeApi([call('1', 'Puffin')]);
    api.on(PLAN, { status: 500 });
    const { panel, save } = await choosePuffin(api);

    await save('2027-03-01 16:45');

    expect(await within(panel).findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(within(panel).getByRole('textbox')).toHaveValue('2027-03-01 16:45');
  });

  it('starts no second save while one is running', async () => {
    const api = new FakeApi([call('1', 'Puffin')]);
    let finish: () => void = () => undefined;
    const after = new Promise<void>((resolve) => {
      finish = resolve;
    });
    api.on(PLAN, { body: call('1', 'Puffin'), after });
    const { panel, user, saves } = await choosePuffin(api);

    await user.dblClick(within(panel).getByRole('button', { name: 'Accept suggestion' }));

    expect(within(panel).getByRole('button', { name: 'Save plan' })).toBeDisabled();
    expect(saves()).toHaveLength(1);
    finish();
    await waitFor(() => {
      expect(within(panel).getByRole('button', { name: 'Save plan' })).toBeEnabled();
    });
  });
});
