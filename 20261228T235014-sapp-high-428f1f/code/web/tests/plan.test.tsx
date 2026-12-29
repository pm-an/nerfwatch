import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { aCall, borealis, FakeHarbour, openBoard } from './harbour';

const aurora = aCall();
const address = `/?call=${aurora.id}`;

async function openPlan(harbour: FakeHarbour) {
  openBoard(harbour, address);
  const region = await screen.findByRole('region', { name: 'Plan Aurora' });
  await within(region).findByRole('button', { name: 'Accept suggestion' });
  return region;
}

async function enterArrival(region: HTMLElement, text: string) {
  const user = userEvent.setup();
  const field = within(region).getByLabelText('Arrival (UTC)');
  await user.clear(field);
  await user.type(field, text);
  await user.click(within(region).getByRole('button', { name: 'Save plan' }));
}

describe('planning a call', () => {
  it('opens a chosen call and puts it in the address', async () => {
    const user = userEvent.setup();
    const router = openBoard(new FakeHarbour(aurora));

    await user.click(await screen.findByRole('button', { name: /Aurora/ }));

    const region = await screen.findByRole('region', { name: 'Plan Aurora' });
    expect(await within(region).findByText('Berth B, 1 Mar 16:45')).toBeVisible();
    expect(router.state.location.search.call).toBe(aurora.id);
    expect(within(region).getByText('1 Mar 15:45 to 1 Mar 22:05')).toBeVisible();
  });

  it('previews the suggestion in the chart, but not as a button', async () => {
    await openPlan(new FakeHarbour(aurora));

    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Aurora')).toBeVisible();
    expect(within(chart).queryByRole('button')).not.toBeInTheDocument();
  });

  it('says so when no slot fits', async () => {
    const harbour = new FakeHarbour(aurora);
    harbour.slot = null;
    openBoard(harbour, address);

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('saves the suggestion with the revision it has seen', async () => {
    const harbour = new FakeHarbour(aurora);
    const region = await openPlan(harbour);
    harbour.onSave = () => {
      harbour.board.calls = [
        { ...aurora, status: 'Planned', plannedBerth: 'B', plannedArrival: '2027-03-01T16:45:00Z', revision: 2 },
      ];
      return { status: 200, body: {} };
    };

    await userEvent.click(within(region).getByRole('button', { name: 'Accept suggestion' }));

    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(harbour.saves).toEqual([
      {
        method: 'PUT',
        path: `/api/calls/${aurora.id}/plan`,
        body: { berth: 'B', arrival: '2027-03-01T16:45:00.000Z', expectedRevision: 1 },
      },
    ]);
  });

  it.each(['tomorrow', '2027-02-30 10:00', '2027-03-01T16:45'])('refuses the arrival "%s" and sends nothing', async (text) => {
    const harbour = new FakeHarbour(aurora);
    const region = await openPlan(harbour);

    await enterArrival(region, text);

    expect(within(region).getByLabelText('Arrival (UTC)')).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
    expect(harbour.saves).toHaveLength(0);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const harbour = new FakeHarbour(aurora);
    const region = await openPlan(harbour);
    harbour.onSave = () => ({ status: 422, body: { violations: ['channel.depth', 'berth.occupied'] } });

    await userEvent.selectOptions(within(region).getByLabelText('Berth'), 'C');
    await enterArrival(region, '2027-03-01 12:00');

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(within(region).getByLabelText('Berth')).toHaveValue('C');
    expect(within(region).getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 12:00');
  });

  it('shows the latest state after a conflict, so that saving again works', async () => {
    const harbour = new FakeHarbour(aurora);
    const region = await openPlan(harbour);
    harbour.onSave = () => {
      harbour.board.calls = [{ ...aurora, status: 'NeedsReplan', revision: 5 }];
      return { status: 409, body: {} };
    };

    await enterArrival(region, '2027-03-01 17:00');

    expect(await screen.findByText('Someone else changed this call. The latest state is shown.')).toBeVisible();
    const toReplan = screen.getByRole('list', { name: 'Needs a new plan' });
    expect(within(toReplan).getByRole('button', { name: /Aurora/ })).toBeVisible();
    harbour.onSave = () => ({ status: 200, body: {} });
    await userEvent.click(within(region).getByRole('button', { name: 'Save plan' }));
    await waitFor(() => {
      expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    });
    expect(harbour.saves.at(-1)?.body).toMatchObject({ arrival: '2027-03-01T17:00:00.000Z', expectedRevision: 5 });
  });

  it.each([{ status: 500, body: null }, new TypeError('No network')])(
    'keeps the entry after another failure',
    async (answer) => {
      const harbour = new FakeHarbour(aurora);
      const region = await openPlan(harbour);
      harbour.onSave = () => answer;

      await enterArrival(region, '2027-03-01 17:00');

      expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
      expect(within(region).getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 17:00');
    },
  );

  it('starts one save at a time', async () => {
    const harbour = new FakeHarbour(aurora, borealis);
    const region = await openPlan(harbour);
    harbour.onSave = () => new Promise(() => undefined);

    await userEvent.dblClick(within(region).getByRole('button', { name: 'Accept suggestion' }));

    await waitFor(() => {
      expect(within(region).getByRole('button', { name: 'Save plan' })).toBeDisabled();
    });
    expect(within(region).getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
    expect(harbour.saves).toHaveLength(1);
  });
});
