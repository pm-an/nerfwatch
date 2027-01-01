import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import { aurora, FakeApi, harbour, json, later, ostara } from './fakeApi';
import { renderBoard } from './renderBoard';

const withCall = `/?from=2027-03-01T00:00:00.000Z&call=${aurora.id}`;
const openPlan = () => screen.findByRole('region', { name: 'Plan Aurora' });
const arrivalField = () => screen.findByRole('textbox', { name: 'Arrival (UTC)' });

async function enterPlan(user: ReturnType<typeof renderBoard>['user'], arrival: string) {
  await user.selectOptions(await screen.findByRole('combobox', { name: 'Berth' }), 'B');
  await user.type(await arrivalField(), arrival);
  await user.click(screen.getByRole('button', { name: 'Save plan' }));
}

describe('plan of one call', () => {
  let api: FakeApi;
  beforeEach(() => {
    api = new FakeApi();
  });

  it('opens from the list, keeps the choice in the address and takes the focus', async () => {
    const { user, search } = renderBoard(api);

    await user.click(await screen.findByRole('button', { name: /^Aurora/ }));

    const region = await openPlan();
    expect(region).toHaveFocus();
    expect(search()).toMatchObject({ call: aurora.id });
    expect(await within(region).findByText('Berth B, 1 Mar 16:45')).toBeVisible();
    expect(within(region).getByText('1 Mar 15:45 to 1 Mar 22:05')).toBeVisible();
  });

  it('previews the suggestion in the chart, but not as a button', async () => {
    renderBoard(api, withCall);

    await screen.findByText('Berth B, 1 Mar 16:45');
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Aurora')).toBeVisible();
    expect(within(chart).queryByRole('button', { name: /Aurora/ })).toBeNull();
  });

  it('saves the accepted suggestion once and shows the new stay', async () => {
    const save = later();
    api.save = save.answer;
    const { user } = renderBoard(api, withCall);

    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    expect(screen.getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Save plan' })).toBeDisabled();
    const planned = { ...aurora, status: 'Planned', plannedBerth: 'B', plannedArrival: '2027-03-01T16:45:00Z', revision: 2 };
    api.board = () => json({ ...harbour, calls: [ostara, planned] });
    save.resolve(json(planned));

    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(api.saves).toEqual([
      { method: 'PUT', path: `/api/calls/${aurora.id}/plan`, body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 } },
    ]);
  });

  it('says when no slot fits', async () => {
    api.suggestion = () => json({ slot: null });
    renderBoard(api, withCall);

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).toBeNull();
  });

  it.each(['1 March', '2027-02-30 10:00', '2027-03-01 25:00', '2027-03-01T16:45', ' '])('sends nothing for the arrival "%s"', async (text) => {
    const { user } = renderBoard(api, withCall);

    await enterPlan(user, text);

    expect(await arrivalField()).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
    expect(api.saves).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    api.save = () => json({ violations: ['tide.unknown', 'channel.busy'] }, 422);
    const { user } = renderBoard(api, withCall);

    await enterPlan(user, '2027-03-01 09:00');

    const alert = await screen.findByRole('alert');
    expect(within(alert).getByText('The tide is not known for the whole visit.')).toBeVisible();
    expect(within(alert).getByText('Another ship uses the channel at that time.')).toBeVisible();
    expect(await arrivalField()).toHaveValue('2027-03-01 09:00');
    expect(screen.getByRole('combobox', { name: 'Berth' })).toHaveValue('B');
  });

  it('shows the new state after a conflict, so that saving again works', async () => {
    api.save = () => json({}, 409);
    const { user } = renderBoard(api, withCall);
    await openPlan();
    api.board = () => json({ ...harbour, calls: [{ ...aurora, revision: 7 }] });

    await enterPlan(user, '2027-03-01 09:00');
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    api.save = () => json(aurora);
    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    await waitFor(() => {
      expect(screen.queryByRole('alert')).toBeNull();
    });
    expect(api.saves.map((save) => save.body)).toEqual([
      { berth: 'B', arrival: '2027-03-01T09:00:00.000Z', expectedRevision: 1 },
      { berth: 'B', arrival: '2027-03-01T09:00:00.000Z', expectedRevision: 7 },
    ]);
  });

  it('tells about the conflict when the call is gone from the board, and moves the focus to the chart', async () => {
    api.save = () => json({}, 409);
    const { user } = renderBoard(api, withCall);
    await openPlan();
    api.board = () => json({ ...harbour, calls: [] });

    await enterPlan(user, '2027-03-01 09:00');

    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
    expect(screen.getByRole('region', { name: 'Harbour chart' })).toHaveFocus();
  });

  it.each([500, 404])('keeps the entry when saving fails with %s', async (status) => {
    api.save = () => json({}, status);
    const { user } = renderBoard(api, withCall);

    await enterPlan(user, '2027-03-01 09:00');

    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(await arrivalField()).toHaveValue('2027-03-01 09:00');
  });
});
