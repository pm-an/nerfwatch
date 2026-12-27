import { fireEvent, screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import type { Slot } from '../src/api/client';
import { button, call, Harbour, json, openBoard, planned } from './harbour';

let harbour: Harbour;

const savePetrel = (body: unknown) => {
  const { berth, arrival } = body as Slot;
  const saved = planned('Petrel', berth, arrival);
  harbour.calls = [saved];
  return json(saved);
};

beforeEach(() => {
  harbour = new Harbour();
  harbour.calls = [call('Petrel')];
  harbour.answers.set('PUT /plan', savePetrel);
});

const openPlan = async () => {
  const board = openBoard();
  await board.user.click(await button(/Petrel.*Priority/));
  return { ...board, region: within(await screen.findByRole('region', { name: 'Plan Petrel' })) };
};

const enterArrival = async ({ user, region }: Awaited<ReturnType<typeof openPlan>>, text: string) => {
  await user.clear(region.getByLabelText('Arrival (UTC)'));
  await user.type(region.getByLabelText('Arrival (UTC)'), `${text}{Enter}`);
};

describe('planning a call', () => {
  it('puts the choice in the address, shows the water and accepts the suggestion', async () => {
    const { user, region, search } = await openPlan();

    expect(search().get('call')).toBe('id-Petrel');
    expect(await region.findByText('Berth B, 1 Mar 16:45')).toBeVisible();
    expect(region.getByText('1 Mar 03:20 to 1 Mar 09:50')).toBeVisible();
    await user.click(region.getByRole('button', { name: 'Accept suggestion' }));

    expect(await button('Petrel, berth B, 1 Mar 16:45')).toBeVisible();
    expect(harbour.saves).toEqual([
      { request: 'PUT /api/calls/id-Petrel/plan', body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 } },
    ]);
  });

  it('opens from a link', async () => {
    openBoard('/?from=2027-03-01T00:00:00Z&call=id-Petrel');

    expect(await screen.findByRole('region', { name: 'Plan Petrel' })).toBeVisible();
  });

  it('draws the suggestion in the chart, but not as a button', async () => {
    await openPlan();
    const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));

    expect(await chart.findByText('Petrel')).toBeVisible();
    expect(chart.queryByRole('button')).not.toBeInTheDocument();
  });

  it('says so when no slot fits', async () => {
    harbour.slot = null;
    const { region } = await openPlan();

    expect(await region.findByText('No slot fits in the next 48 hours')).toBeVisible();
    expect(region.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it.each(['1 March', '2027-02-30 10:00', '2027-03-01T10:00', ''])('sends nothing for the time "%s"', async (text) => {
    const plan = await openPlan();
    await enterArrival(plan, text);

    expect(await plan.region.findByText('Use the format 2027-03-01 16:45')).toBeVisible();
    expect(harbour.saves).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    harbour.answers.set('PUT /plan', () => json({ violations: ['tide.unknown', 'berth.occupied'] }, 422));
    const plan = await openPlan();
    await plan.user.selectOptions(plan.region.getByLabelText('Berth'), 'B');
    await enterArrival(plan, '2027-03-09 10:00');

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The tide is not known for the whole visit.');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(plan.region.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-09 10:00');
    expect(plan.region.getByLabelText('Berth')).toHaveValue('B');
  });

  it('shows the new state after a conflict, so that saving again works', async () => {
    harbour.answers.set('PUT /plan', (body) => {
      if ((body as { expectedRevision: number }).expectedRevision === 4) {
        return savePetrel(body);
      }
      harbour.calls = [call('Petrel', { revision: 4, priority: 5 })];
      return json({}, 409);
    });
    const { user, region } = await openPlan();
    await user.click(region.getByRole('button', { name: 'Save plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    expect(await button(/Petrel.*Priority 5/)).toBeVisible();
    await user.click(region.getByRole('button', { name: 'Save plan' }));

    expect(await button('Petrel, berth A, 1 Mar 10:00')).toBeVisible();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('still tells the planner when someone else cancelled the call', async () => {
    harbour.answers.set('PUT /plan', () => {
      harbour.calls = [];
      return json({}, 409);
    });
    const { user, region } = await openPlan();
    await user.click(region.getByRole('button', { name: 'Save plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
    expect(screen.queryByRole('region', { name: 'Plan Petrel' })).not.toBeInTheDocument();
  });

  it.each([
    ['an error of the server', () => json({}, 500)],
    ['no answer', () => Promise.reject(new TypeError('Failed to fetch'))],
  ])('keeps what was entered after %s', async (_, answer) => {
    harbour.answers.set('PUT /plan', answer);
    const plan = await openPlan();
    await enterArrival(plan, '2027-03-01 17:00');

    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(plan.region.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 17:00');
  });

  it('starts one save at a time', async () => {
    let finish: (answer: Response) => void = () => undefined;
    harbour.answers.set('PUT /plan', () => new Promise((resolve) => { finish = resolve; }));
    const { region } = await openPlan();
    const accept = await region.findByRole('button', { name: 'Accept suggestion' });
    const save = region.getByRole('button', { name: 'Save plan' });

    fireEvent.click(accept);
    fireEvent.click(accept);
    fireEvent.click(save);

    await waitFor(() => { expect(save).toBeDisabled(); });
    expect(accept).toBeDisabled();
    expect(harbour.saves).toHaveLength(1);
    finish(json({}, 500));
    await waitFor(() => { expect(save).toBeEnabled(); });
  });
});
