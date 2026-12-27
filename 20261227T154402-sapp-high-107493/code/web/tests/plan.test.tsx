import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { board, fakeHarbour, tern, type Answer } from './fakeHarbour';
import { renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const planUrl = `PUT /api/calls/${tern.id}/plan`;
const linked = `/?from=2027-03-01T00:00:00.000Z&call=${tern.id}`;

async function openPanel() {
  const panel = await screen.findByRole('region', { name: 'Plan Tern' });
  await within(panel).findByText('Berth B, 1 Mar 16:45');
  return panel;
}

async function savePlan(user: ReturnType<typeof renderBoard>['user'], arrival: string) {
  const panel = await openPanel();
  await user.selectOptions(within(panel).getByRole('combobox', { name: 'Berth' }), 'B');
  await user.type(within(panel).getByRole('textbox', { name: 'Arrival (UTC)' }), arrival);
  await user.click(within(panel).getByRole('button', { name: 'Save plan' }));
  return panel;
}

describe('planning one call', () => {
  it('opens the call from the list and keeps it in the URL', async () => {
    fakeHarbour();
    const { router, user } = renderBoard();

    await user.click(await screen.findByRole('button', { name: /Tern.*Priority 3/ }));

    await openPanel();
    expect(router.state.location.search).toMatchObject({ call: tern.id });
  });

  it('accepts the suggestion with the revision it saw', async () => {
    const harbour = fakeHarbour({ [planUrl]: () => ({ body: { ...tern, status: 'Planned' } }) });
    const { user } = renderBoard(linked);
    const panel = await openPanel();

    await user.click(within(panel).getByRole('button', { name: 'Accept suggestion' }));

    await waitFor(() => {
      expect(harbour.saves().map((request) => request.body)).toEqual([{ berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 }]);
    });
  });

  it('says when no slot fits and offers nothing to accept', async () => {
    fakeHarbour({ [`GET /api/calls/${tern.id}/suggestion`]: () => ({ body: { slot: null } }) });
    renderBoard(linked);

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).toBeNull();
  });

  it.each(['tomorrow', '2027-02-30 10:00', ''])('sends nothing for the arrival "%s"', async (arrival) => {
    const harbour = fakeHarbour();
    const { user } = renderBoard(linked);
    const panel = await openPanel();

    if (arrival) {
      await user.type(within(panel).getByRole('textbox', { name: 'Arrival (UTC)' }), arrival);
    }
    await user.click(within(panel).getByRole('button', { name: 'Save plan' }));

    expect(within(panel).getByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
    expect(harbour.saves()).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    fakeHarbour({ [planUrl]: () => ({ status: 422, body: { violations: ['channel.depth', 'berth.depth'] } }) });
    const { user } = renderBoard(linked);

    const panel = await savePlan(user, '2027-03-01 12:45');

    const alert = await within(panel).findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is too shallow during the stay.');
    expect(within(panel).getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 12:45');
    expect(within(panel).getByRole('combobox', { name: 'Berth' })).toHaveValue('B');
  });

  it('tells about a change by someone else and saves with the new revision', async () => {
    let revision = 1;
    const harbour = fakeHarbour({
      'GET /api/board': () => ({ body: board([{ ...tern, revision }]) }),
      [planUrl]: () => (revision === 1 ? ((revision = 2), { status: 409 }) : { body: { ...tern, revision: 3 } }),
    });
    const { user } = renderBoard(linked);
    const panel = await savePlan(user, '2027-03-01 16:45');

    expect(await within(panel).findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    await user.click(within(panel).getByRole('button', { name: 'Save plan' }));

    await waitFor(() => { expect(harbour.saves()).toHaveLength(2); });
    expect(harbour.saves()[1]?.body).toMatchObject({ expectedRevision: 2 });
  });

  it('keeps the values when saving fails', async () => {
    fakeHarbour({ [planUrl]: () => ({ status: 500 }) });
    const { user } = renderBoard(linked);

    const panel = await savePlan(user, '2027-03-01 16:45');

    expect(await within(panel).findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(within(panel).getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 16:45');
  });

  it('starts no second save while one is on its way', async () => {
    let finish: (answer: Answer) => void = () => undefined;
    fakeHarbour({ [planUrl]: () => new Promise((resolve) => { finish = resolve; }) });
    const { user } = renderBoard(linked);
    const panel = await openPanel();

    await user.click(within(panel).getByRole('button', { name: 'Accept suggestion' }));

    expect(within(panel).getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
    expect(within(panel).getByRole('button', { name: 'Save plan' })).toBeDisabled();
    finish({ body: tern });
    await waitFor(() => { expect(within(panel).getByRole('button', { name: 'Save plan' })).toBeEnabled(); });
  });
});
