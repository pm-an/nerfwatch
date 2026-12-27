import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, fakeApi, harbour, saves } from './fakeHarbour';
import { renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const panel = () => screen.findByRole('region', { name: 'Plan Tern' });

const opened = '/?from=2027-03-01T00:00:00Z&call=tern';

describe('planning one call', () => {
  it('opens from the list and keeps the choice in the URL', async () => {
    fakeApi();
    const { user, search } = renderBoard();

    await user.click(await screen.findByRole('button', { name: /Tern/ }));

    const region = await panel();
    expect(search()).toMatchObject({ call: 'tern' });
    expect(await within(region).findByText('Berth B, 1 Mar 16:45')).toBeInTheDocument();
    expect(within(region).getByRole('heading', { name: 'Plan Tern' })).toHaveFocus();
  });

  it('accepts the suggestion with the revision it has seen', async () => {
    const fake = fakeApi();
    const { user } = renderBoard(opened);

    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));

    await waitFor(() => {
      expect(saves(fake)).toEqual([
        { method: 'PUT', url: '/api/calls/tern/plan', body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 } },
      ]);
    });
  });

  it('has nothing to accept without a slot', async () => {
    fakeApi({ suggestion: { slot: null } });
    renderBoard(opened);

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it.each(['1 March', '2027-02-30 10:00', ''])('sends nothing for the time "%s"', async (entry) => {
    const fake = fakeApi();
    const { user } = renderBoard(opened);
    const region = await panel();

    if (entry) {
      await user.type(within(region).getByRole('textbox', { name: 'Arrival (UTC)' }), entry);
    }
    await user.click(within(region).getByRole('button', { name: 'Save plan' }));

    expect(within(region).getByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
    expect(saves(fake)).toHaveLength(0);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const fake = fakeApi({ saves: [{ status: 422, body: { violations: ['channel.depth', 'berth.power'] } }] });
    const { user } = renderBoard(opened);
    const region = await panel();
    await user.selectOptions(within(region).getByRole('combobox', { name: 'Berth' }), 'B');
    await user.type(within(region).getByRole('textbox', { name: 'Arrival (UTC)' }), '2027-03-01 12:00');

    await user.click(within(region).getByRole('button', { name: 'Save plan' }));

    const alert = await within(region).findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth has no shore power.');
    expect(within(region).getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 12:00');
    expect(within(region).getByRole('combobox', { name: 'Berth' })).toHaveValue('B');
    expect(saves(fake)[0]?.body).toMatchObject({ berth: 'B', arrival: '2027-03-01T12:00:00Z' });
  });

  it('shows the latest state after a conflict, so that saving again works', async () => {
    const fake = fakeApi({ saves: [{ status: 409, body: {} }] });
    const { user } = renderBoard(opened);
    const region = await panel();
    await user.type(within(region).getByRole('textbox', { name: 'Arrival (UTC)' }), '2027-03-01 16:45');
    fake.board = harbour([call('tern', 'Tern', { revision: 5 })]);

    await user.click(within(region).getByRole('button', { name: 'Save plan' }));
    expect(await within(region).findByRole('alert')).toHaveTextContent(
      'Someone else changed this call. The latest state is shown.',
    );
    await user.click(within(region).getByRole('button', { name: 'Save plan' }));

    await waitFor(() => {
      expect(saves(fake).map((request) => request.body)).toMatchObject([{ expectedRevision: 1 }, { expectedRevision: 5 }]);
    });
  });

  it('keeps the entered values when saving fails otherwise', async () => {
    fakeApi({ saves: [{ status: 500, body: {} }] });
    const { user } = renderBoard(opened);
    const region = await panel();
    const arrival = within(region).getByRole('textbox', { name: 'Arrival (UTC)' });
    await user.type(arrival, '2027-03-01 16:45');

    await user.click(within(region).getByRole('button', { name: 'Save plan' }));

    expect(await within(region).findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(arrival).toHaveValue('2027-03-01 16:45');
  });
});
