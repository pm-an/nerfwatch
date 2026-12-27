import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { FakeHarbour, makeCall } from './fakeHarbour';
import { openBoard } from './openBoard';

const address = '/?from=2027-03-01T00:00:00Z';

async function openPlan(calls = [makeCall('a', 'Aurora')]) {
  const harbour = new FakeHarbour(calls);
  const user = openBoard(`${address}&call=a`);
  const region = await screen.findByRole('region', { name: 'Plan Aurora' });
  await within(region).findByText('Berth B, 1 Mar 16:45');
  return { harbour, user, region };
}

function getArrival(): HTMLElement {
  return screen.getByRole('textbox', { name: 'Arrival (UTC)' });
}

function getBerth(): HTMLElement {
  return screen.getByRole('combobox', { name: 'Berth' });
}

describe('plan of one call', () => {
  it('opens from the list, takes the focus and puts the call in the address', async () => {
    new FakeHarbour([makeCall('a', 'Aurora')]);
    const user = openBoard(address);

    await user.click(await screen.findByRole('button', { name: /Aurora/ }));

    const region = await screen.findByRole('region', { name: 'Plan Aurora' });
    expect(within(region).getByRole('heading', { name: 'Plan Aurora' })).toHaveFocus();
    expect(new URLSearchParams(window.location.search).get('call')).toBe('a');
  });

  it('says when the channel is deep enough for the ship', async () => {
    const { region } = await openPlan();

    expect(within(region).getByText('1 Mar 15:45 to 1 Mar 22:05')).toBeInTheDocument();
  });

  it('previews the suggestion in the chart, not as a button', async () => {
    await openPlan();

    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Aurora')).toBeInTheDocument();
    expect(within(chart).queryByRole('button', { name: /Aurora/ })).not.toBeInTheDocument();
  });

  it('accepts the suggestion with the known revision and closes', async () => {
    const { harbour, user } = await openPlan([makeCall('a', 'Aurora', { revision: 7 })]);

    await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));

    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(harbour.sent('PUT')).toMatchObject([
      { path: '/api/calls/a/plan', body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 7 } },
    ]);
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Plan Aurora' })).not.toBeInTheDocument();
    });
    expect(document.body).not.toHaveFocus();
  });

  it('says so when there is no slot', async () => {
    const harbour = new FakeHarbour([makeCall('a', 'Aurora')]);
    harbour.slot = null;
    openBoard(`${address}&call=a`);

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it.each(['1 March', '2027-02-30 10:00', '2027-03-01 24:00', '2027-03-01T10:00'])('refuses the time "%s" and sends nothing', async (text) => {
    const { harbour, user } = await openPlan();
    await user.clear(getArrival());
    await user.type(getArrival(), text);

    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    expect(getArrival()).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
    expect(getArrival()).toBeInvalid();
    expect(harbour.sent('PUT')).toHaveLength(0);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const { harbour, user } = await openPlan();
    harbour.refuseOnce('PUT', 422, ['tide.unknown', 'berth.length']);
    await user.selectOptions(getBerth(), 'A');
    await user.clear(getArrival());
    await user.type(getArrival(), '2027-03-02 09:30');

    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    const alert = await screen.findByRole('alert');
    expect(within(alert).getByText('The tide is not known for the whole visit.')).toBeInTheDocument();
    expect(within(alert).getByText('The berth is too short for this ship.')).toBeInTheDocument();
    expect(getArrival()).toHaveValue('2027-03-02 09:30');
    expect(getBerth()).toHaveValue('A');
  });

  it('shows the new state after a conflict, so that saving again works', async () => {
    const { harbour, user } = await openPlan();
    harbour.refuseOnce('PUT', 409);
    harbour.change('a', { priority: 5 });

    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    expect(screen.getByRole('button', { name: /Aurora.*Priority 5/ })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' });
    expect(harbour.sent('PUT')).toMatchObject([{ body: { expectedRevision: 1 } }, { body: { expectedRevision: 2 } }]);
  });

  it('keeps what was entered after another failure', async () => {
    const { harbour, user } = await openPlan();
    harbour.refuseOnce('PUT', 500);
    await user.selectOptions(getBerth(), 'A');

    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(getBerth()).toHaveValue('A');
  });

  it('starts no other save while one is running', async () => {
    const { harbour, user } = await openPlan();
    const finish = harbour.holdOnce('PUT');

    await user.dblClick(screen.getByRole('button', { name: 'Accept suggestion' }));

    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Save plan' })).toBeDisabled();
    });
    expect(screen.getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
    expect(harbour.sent('PUT')).toHaveLength(1);
    finish({ status: 500, body: {} });
    await screen.findByRole('alert');
    expect(screen.getByRole('button', { name: 'Accept suggestion' })).toBeEnabled();
  });

  it('keeps the form of a call that left the board and says so', async () => {
    const { harbour, user } = await openPlan();
    harbour.refuseOnce('PUT', 409);
    harbour.board = { ...harbour.board, calls: [] };

    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    expect(await screen.findByText(/This ship is not on the board now/)).toBeInTheDocument();
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
  });
});
