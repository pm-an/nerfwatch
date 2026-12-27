import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FakeHarbour, json, problem, shipCall } from './fakeHarbour';
import { renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

async function openPlan(prepare: (harbour: FakeHarbour, planRequest: string) => void = () => undefined) {
  const tern = shipCall('Tern');
  const harbour = new FakeHarbour(tern);
  prepare(harbour, `PUT /api/calls/${tern.id}/plan`);
  const board = renderBoard(`/?call=${tern.id}`);
  const region = within(await screen.findByRole('region', { name: 'Plan Tern' }));
  return { ...board, harbour, tern, region };
}

async function savePlan({ user, region }: Awaited<ReturnType<typeof openPlan>>, arrival: string) {
  await user.selectOptions(region.getByRole('combobox', { name: 'Berth' }), 'B');
  await user.clear(region.getByRole('textbox', { name: 'Arrival (UTC)' }));
  await user.type(region.getByRole('textbox', { name: 'Arrival (UTC)' }), arrival);
  await user.click(region.getByRole('button', { name: 'Save plan' }));
}

describe('plan of one call', () => {
  it('opens from the list, moves the focus there and is kept in the address', async () => {
    const tern = shipCall('Tern');
    new FakeHarbour(tern);
    const { user, search } = renderBoard();

    await user.click(await screen.findByRole('button', { name: /Tern/ }));

    expect(await screen.findByRole('region', { name: 'Plan Tern' })).toBeVisible();
    expect(screen.getByRole('heading', { name: 'Plan Tern' })).toHaveFocus();
    expect(search()).toEqual({ call: tern.id });
  });

  it('shows when the water is deep enough and previews the suggestion in the chart', async () => {
    const { region } = await openPlan();

    expect(await region.findByText('Berth B, 1 Mar 16:45')).toBeVisible();
    expect(region.getByText('1 Mar 03:20 to 1 Mar 09:55')).toBeVisible();
    const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
    expect(chart.getByText('proposed')).toBeVisible();
    expect(chart.queryByRole('button')).not.toBeInTheDocument();
  });

  it('has nothing to accept without a slot', async () => {
    const { region } = await openPlan((harbour) => {
      harbour.slot = null;
    });

    expect(await region.findByText('No slot fits in the next 48 hours')).toBeVisible();
    expect(region.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('saves an own berth and time with the revision of the call', async () => {
    const plan = await openPlan();

    await savePlan(plan, '2027-03-01 17:30');

    expect(await screen.findByRole('button', { name: 'Tern, berth B, 1 Mar 17:30' })).toBeVisible();
    expect(plan.harbour.sent('PUT').map(({ body }) => body)).toEqual([
      { berth: 'B', arrival: '2027-03-01T17:30:00.000Z', expectedRevision: 1 },
    ]);
  });

  it.each(['1 March', '2027-02-30 10:00', '2027-03-01 24:10', ' '])('refuses the time "%s" and sends nothing', async (time) => {
    const plan = await openPlan();

    await savePlan(plan, time);

    expect(plan.region.getByRole('textbox')).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
    expect(plan.harbour.sent('PUT')).toHaveLength(0);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const plan = await openPlan((harbour, planRequest) => {
      harbour.instead.set(planRequest, () => problem(422, { violations: ['channel.depth', 'berth.occupied'] }));
    });

    await savePlan(plan, '2027-03-01 12:00');

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The channel is too shallow while the ship passes.');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(plan.region.getByRole('textbox')).toHaveValue('2027-03-01 12:00');
    expect(plan.region.getByRole('combobox')).toHaveValue('B');
  });

  it('tells about a change by someone else and saves on the new revision after that', async () => {
    const plan = await openPlan();
    plan.harbour.change(plan.tern.id, { revision: 4 });

    await savePlan(plan, '2027-03-01 17:30');
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    await plan.user.click(plan.region.getByRole('button', { name: 'Save plan' }));

    expect(await screen.findByRole('button', { name: 'Tern, berth B, 1 Mar 17:30' })).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('also tells it when the call left the board', async () => {
    const plan = await openPlan((harbour, planRequest) => {
      harbour.instead.set(planRequest, () => {
        harbour.board.calls = [];
        return problem(409);
      });
    });

    await savePlan(plan, '2027-03-01 17:30');

    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
    expect(screen.queryByRole('region', { name: 'Plan Tern' })).not.toBeInTheDocument();
  });

  it.each([
    ['a server error', () => problem(500)],
    ['a lost connection', () => Promise.reject(new TypeError('offline'))],
  ])('keeps the entered values after %s', async (_, answer) => {
    const plan = await openPlan((harbour, planRequest) => {
      harbour.instead.set(planRequest, answer);
    });

    await savePlan(plan, '2027-03-01 17:30');

    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(plan.region.getByRole('textbox')).toHaveValue('2027-03-01 17:30');
  });

  it('never saves twice at the same time', async () => {
    let finish: (answer: Response) => void = () => undefined;
    const { user, region, harbour } = await openPlan((prepared, planRequest) => {
      prepared.instead.set(
        planRequest,
        () =>
          new Promise((resolve) => {
            finish = resolve;
          }),
      );
    });

    await user.dblClick(await region.findByRole('button', { name: 'Accept suggestion' }));

    await waitFor(() => {
      expect(region.getByRole('button', { name: 'Save plan' })).toBeDisabled();
    });
    expect(region.getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
    expect(harbour.sent('PUT')).toHaveLength(1);
    finish(json({}));
    await waitFor(() => {
      expect(region.getByRole('button', { name: 'Save plan' })).toBeEnabled();
    });
  });
});
