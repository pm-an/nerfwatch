import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { aCall, aPlannedCall, FakeHarbour, held, openBoard, problem } from './harbour';

const address = '/?from=2027-03-01T00:00:00Z&call=aurora';
const planPath = '/api/calls/aurora/plan';
const panel = async () => within(await screen.findByRole('region', { name: 'Plan Aurora' }));

async function enter(user: ReturnType<typeof openBoard>, berth: string, arrival: string) {
  const plan = await panel();
  await user.selectOptions(plan.getByLabelText('Berth'), berth);
  await user.clear(plan.getByLabelText('Arrival (UTC)'));
  await user.type(plan.getByLabelText('Arrival (UTC)'), arrival);
  await user.click(plan.getByRole('button', { name: 'Save plan' }));
  return plan;
}

describe('choosing a call', () => {
  it('opens its plan, puts it in the address and moves the keyboard there', async () => {
    const user = openBoard(new FakeHarbour({ calls: [aCall()] }));
    await user.click(await screen.findByRole('button', { name: /Aurora/ }));

    const plan = await panel();
    expect(new URLSearchParams(window.location.search).get('call')).toBe('aurora');
    expect(plan.getByRole('heading', { name: 'Plan Aurora' })).toHaveFocus();
    expect(await plan.findByText('Berth B, 1 Mar 16:45')).toBeVisible();
  });

  it('works for a planned stay in the chart', async () => {
    const user = openBoard(new FakeHarbour({ calls: [aPlannedCall()] }), '/?from=2027-03-01T00:00:00Z');
    await user.click(await screen.findByRole('button', { name: 'Tern, berth B, 1 Mar 16:45' }));

    expect(await screen.findByRole('region', { name: 'Plan Tern' })).toBeVisible();
  });

  it('shows when the water lets the ship move', async () => {
    openBoard(new FakeHarbour({ calls: [aCall()] }), address);

    // The ship needs 2.4 m of tide, which both high waters of this day give.
    const spans = (await panel()).getAllByText(/^1 Mar \d\d:\d\d to 1 Mar \d\d:\d\d$/);
    expect(spans).toHaveLength(2);
  });

  it('draws the suggestion in the chart, but not over the same saved place', async () => {
    const harbour = new FakeHarbour({ calls: [aCall()] });
    const user = openBoard(harbour, address);
    const chart = within(await screen.findByRole('region', { name: 'Harbour chart' }));
    expect(await chart.findByText('Aurora')).toBeVisible();
    expect(chart.queryByRole('button')).not.toBeInTheDocument();

    harbour.board = { ...harbour.board, calls: [aPlannedCall({ id: 'aurora', vesselName: 'Aurora' })] };
    await user.click((await panel()).getByRole('button', { name: 'Accept suggestion' }));

    expect(await chart.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(chart.getAllByText('Aurora')).toHaveLength(1);
  });

  it('says so when no slot fits', async () => {
    const harbour = new FakeHarbour({ calls: [aCall()] });
    harbour.slot = null;
    openBoard(harbour, address);

    const plan = await panel();
    expect(await plan.findByText('No slot fits in the next 48 hours')).toBeVisible();
    expect(plan.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('explains when the ship is not on the board', async () => {
    openBoard(new FakeHarbour(), address);

    expect(await screen.findByRole('region', { name: 'This ship is not on the board' })).toBeVisible();
  });
});

describe('saving', () => {
  it('sends the suggestion with the revision on the screen', async () => {
    const harbour = new FakeHarbour({ calls: [aCall({ revision: 4 })] });
    const user = openBoard(harbour, address);
    await user.click(await (await panel()).findByRole('button', { name: 'Accept suggestion' }));

    expect(harbour.sent('PUT', planPath).map(({ body }) => body)).toEqual([{ berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 4 }]);
  });

  it('sends the berth and the time that the planner entered', async () => {
    const harbour = new FakeHarbour({ calls: [aCall()] });
    await enter(openBoard(harbour, address), 'A', '2027-03-01 17:05');

    expect(harbour.sent('PUT', planPath)[0]?.body).toEqual({ berth: 'A', arrival: '2027-03-01T17:05:00Z', expectedRevision: 1 });
  });

  it.each(['tomorrow', '2027-03-01T16:45', '2027-02-30 10:00', '2027-03-01 24:30'])('refuses the time "%s" and sends nothing', async (text) => {
    const harbour = new FakeHarbour({ calls: [aCall()] });
    const plan = await enter(openBoard(harbour, address), 'A', text);

    expect(plan.getByLabelText('Arrival (UTC)')).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
    expect(harbour.sent('PUT', planPath)).toHaveLength(0);
  });

  it('lists every broken rule in words and keeps what was entered', async () => {
    const harbour = new FakeHarbour({ calls: [aCall()] });
    harbour.intercept = ({ method }) => (method === 'PUT' ? problem(422, ['tide.unknown', 'berth.occupied']) : undefined);
    const plan = await enter(openBoard(harbour, address), 'A', '2027-03-01 17:05');

    const alert = within(await plan.findByRole('alert'));
    expect(alert.getAllByRole('listitem').map((item) => item.textContent)).toEqual([
      'The tide is not known for the whole visit.',
      'The berth is taken or too close to another stay.',
    ]);
    expect(plan.getByLabelText('Berth')).toHaveValue('A');
    expect(plan.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 17:05');
  });

  it('loads the new state after a conflict, so that saving again works', async () => {
    const harbour = new FakeHarbour({ calls: [aCall()] });
    harbour.intercept = ({ method }) => {
      if (method !== 'PUT' || harbour.board.calls[0]?.revision === 7) {
        return undefined;
      }

      harbour.board = { ...harbour.board, calls: [aCall({ revision: 7 })] };
      return problem(409);
    };
    const user = openBoard(harbour, address);
    const plan = await enter(user, 'A', '2027-03-01 17:05');
    expect(await plan.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');

    await user.click(plan.getByRole('button', { name: 'Save plan' }));

    expect(harbour.sent('PUT', planPath).at(-1)?.body).toEqual({ berth: 'A', arrival: '2027-03-01T17:05:00Z', expectedRevision: 7 });
  });

  it('keeps what was entered after any other failure', async () => {
    const harbour = new FakeHarbour({ calls: [aCall()] });
    harbour.intercept = ({ method }) => (method === 'PUT' ? problem(503) : undefined);
    const plan = await enter(openBoard(harbour, address), 'A', '2027-03-01 17:05');

    expect(await plan.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(plan.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 17:05');
  });

  it('starts no second save while one is under way', async () => {
    const harbour = new FakeHarbour({ calls: [aCall()] });
    const { released, release } = held();
    harbour.intercept = ({ method }) => (method === 'PUT' ? released : undefined);
    const user = openBoard(harbour, address);
    const plan = await panel();
    await user.dblClick(await plan.findByRole('button', { name: 'Accept suggestion' }));

    expect(plan.getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
    expect(plan.getByRole('button', { name: 'Save plan' })).toBeDisabled();
    release();
    await waitFor(() => {
      expect(plan.getByRole('button', { name: 'Save plan' })).toBeEnabled();
    });
    expect(harbour.sent('PUT', planPath)).toHaveLength(1);
  });
});
