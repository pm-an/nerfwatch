import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import type { DayPlanStay } from '../src/api/client';
import { button, call, Harbour, json, openBoard, planned } from './harbour';

const stays: DayPlanStay[] = [
  { callId: 'id-Petrel', berth: 'A', arrival: '2027-03-01T10:00:00Z', expectedRevision: 1 },
  { callId: 'id-Hav', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
];

let harbour: Harbour;

beforeEach(() => {
  harbour = new Harbour();
  harbour.calls = [call('Petrel'), call('Hav', { status: 'NeedsReplan' }), call('Deep')];
  harbour.dayPlan = { stays, leftOut: ['id-Deep'], cost: 13_000 };
});

const openProposal = async () => {
  const { user } = openBoard();
  await user.click(await button('Plan the day'));
  return { user, region: within(await screen.findByRole('region', { name: 'Day plan' })) };
};

const isClosed = () =>
  waitFor(() => {
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

describe('the day plan', () => {
  it('lists the proposal and draws it in the chart, but not as buttons', async () => {
    const { region } = await openProposal();

    const listed = within(region.getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(listed.map((entry) => entry.textContent)).toEqual(['Petrel, berth A, 1 Mar 10:00', 'Hav, berth B, 1 Mar 16:45']);
    expect(region.getByRole('list', { name: 'Left out' })).toHaveTextContent('Deep');
    const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
    expect(chart.getByText('Petrel')).toBeVisible();
    expect(chart.queryByRole('button')).not.toBeInTheDocument();
  });

  it('knows the name of a ship that came after the board was loaded', async () => {
    const { user } = openBoard();
    await button(/Petrel/);
    harbour.calls = [...harbour.calls, call('New')];
    harbour.dayPlan = {
      stays: [{ callId: 'id-New', berth: 'A', arrival: '2027-03-01T10:00:00Z', expectedRevision: 1 }],
      leftOut: [],
      cost: 0,
    };
    await user.click(await button('Plan the day'));

    expect(await screen.findByText('New, berth A, 1 Mar 10:00')).toBeVisible();
    expect(screen.queryByRole('list', { name: 'Left out' })).not.toBeInTheDocument();
  });

  it('says that it is planning until the answer comes', async () => {
    let finish: (answer: Response) => void = () => undefined;
    harbour.answers.set('GET /api/day-plan', () => new Promise((resolve) => { finish = resolve; }));
    const { user } = openBoard();
    await user.click(await button('Plan the day'));

    expect(await screen.findByText('Planning the day')).toHaveRole('status');
    finish(json(harbour.dayPlan));
    await screen.findByRole('region', { name: 'Day plan' });
    expect(screen.queryByText('Planning the day')).not.toBeInTheDocument();
  });

  it('saves the whole proposal and shows the new stays', async () => {
    harbour.answers.set('PUT /api/day-plan', () => {
      const saved = [planned('Petrel', 'A', '2027-03-01T10:00:00Z'), planned('Hav', 'B', '2027-03-01T16:45:00Z')];
      harbour.calls = [...saved, call('Deep')];
      return json({ calls: saved });
    });
    const { user, region } = await openProposal();
    await user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await button('Petrel, berth A, 1 Mar 10:00')).toBeVisible();
    expect(await button('Hav, berth B, 1 Mar 16:45')).toBeVisible();
    await isClosed();
    expect(harbour.saves).toEqual([{ request: 'PUT /api/day-plan', body: { stays } }]);
  });

  it('sends nothing when it is discarded', async () => {
    const { user, region } = await openProposal();
    await user.click(region.getByRole('button', { name: 'Discard' }));

    await isClosed();
    expect(harbour.saves).toEqual([]);
  });

  it('cannot be accepted without a stay', async () => {
    harbour.dayPlan = { stays: [], leftOut: ['id-Deep'], cost: 0 };
    const { region } = await openProposal();

    expect(region.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });

  it.each([409, 422])('closes and loads the harbour again after a %i', async (status) => {
    harbour.answers.set('PUT /api/day-plan', () => {
      harbour.calls = [call('Other')];
      return json({}, status);
    });
    const { user, region } = await openProposal();
    await user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    await isClosed();
    expect(await button(/Other/)).toBeVisible();
  });

  it('keeps the proposal after any other failure', async () => {
    harbour.answers.set('PUT /api/day-plan', () => json({}, 500));
    const { user, region } = await openProposal();
    await user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeVisible();
  });

  it('says so when there is no proposal', async () => {
    harbour.answers.set('GET /api/day-plan', () => json({}, 500));
    const { user } = openBoard();
    await user.click(await button('Plan the day'));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(await button('Plan the day')).toBeEnabled();
  });
});
