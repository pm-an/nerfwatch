import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { call, FakeApi, harbour, open, planned } from './harbour';

const TERN = '6f1c0c6e-3b7a-4f6e-9a55-0d2b8f0a7c11';
const panel = (vessel = 'Tern') => screen.findByRole('region', { name: `Plan ${vessel}` });
const waitingApi = () => new FakeApi(harbour([call(TERN, 'Tern')]));
const openTern = () => open(`?from=2027-03-01T00:00:00Z&call=${TERN}`);

async function save(user: ReturnType<typeof open>, arrival: string) {
  const region = await panel();
  const field = within(region).getByRole('textbox', { name: 'Arrival (UTC)' });
  await user.clear(field);
  await user.type(field, arrival);
  await user.click(within(region).getByRole('button', { name: 'Save plan' }));
}

describe('planning a call', () => {
  it('opens from the list and puts the call in the link', async () => {
    waitingApi();
    const user = open('?from=2027-03-01T00:00:00Z');

    await user.click(await screen.findByRole('button', { name: /Tern/ }));

    expect(await panel()).toBeInTheDocument();
    expect(window.location.search).toContain(`call=${TERN}`);
  });

  it('accepts the suggestion with the revision on screen', async () => {
    const api = waitingApi();
    api.onWrite = () => [200, planned(TERN, 'Tern', 'B', '2027-03-01T16:45:00Z')];
    const user = openTern();
    const region = await panel();

    expect(await within(region).findByText('Berth B, 1 Mar 16:45')).toBeInTheDocument();
    await user.click(within(region).getByRole('button', { name: 'Accept suggestion' }));

    expect(api.writes).toEqual([
      { method: 'PUT', path: `/api/calls/${TERN}/plan`, body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 } },
    ]);
  });

  it('has nothing to accept without a slot', async () => {
    waitingApi().slot = null;
    openTern();

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('sends nothing for a time in the wrong format', async () => {
    const api = waitingApi();
    const user = openTern();

    await save(user, '1 March 16:45');

    expect(screen.getByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
    expect(api.writes).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    waitingApi().onWrite = () => [422, { violations: ['channel.depth', 'berth.occupied'] }];
    const user = openTern();

    await save(user, '2027-03-01 12:45');

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(screen.getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 12:45');
  });

  it('shows the new state after a conflict, so that saving again works', async () => {
    const api = waitingApi();
    api.onWrite = () => {
      api.board = harbour([call(TERN, 'Tern', { revision: 5 })]);
      return [409, {}];
    };
    const user = openTern();
    await save(user, '2027-03-01 16:45');

    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    await waitFor(() => {
      expect(api.writes).toHaveLength(2);
    });
    expect(api.writes[1]?.body).toMatchObject({ expectedRevision: 5 });
  });

  it('keeps the entered values when saving fails for another reason', async () => {
    waitingApi().onWrite = () => [500, {}];
    const user = openTern();

    await save(user, '2027-03-01 16:45');

    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(screen.getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 16:45');
  });

  it('keeps a call open whose new time is outside the period', async () => {
    const api = waitingApi();
    api.onWrite = () => {
      api.board = harbour([]);
      return [200, planned(TERN, 'Tern', 'B', '2027-03-04T16:45:00Z')];
    };
    const user = openTern();

    await save(user, '2027-03-04 16:45');

    expect(await screen.findByText('Planned: berth B, 4 Mar 16:45')).toBeInTheDocument();
  });
});
