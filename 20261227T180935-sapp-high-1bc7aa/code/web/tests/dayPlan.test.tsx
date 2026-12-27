import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import { aCall, FakeHarbour } from './fakeHarbour';
import { renderBoard } from './renderBoard';

const early = { callId: 'early', berth: 'A', arrival: '2027-03-01T05:00:00Z', expectedRevision: 3 };
const late = { callId: 'late', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 };

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
  harbour.board.calls = [
    aCall({ id: 'late', vesselName: 'Gannet' }),
    aCall({ id: 'early', vesselName: 'Fulmar', revision: 3, status: 'NeedsReplan' }),
    aCall({ id: 'huge', vesselName: 'Long Haul' }),
  ];
  harbour.dayPlan = { stays: [late, early], leftOut: ['huge'], cost: 5000 };
});

async function propose() {
  const page = renderBoard('/?from=2027-03-01T00:00:00Z');
  await page.user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  const region = await screen.findByRole('region', { name: 'Day plan' });
  return { ...page, region };
}

const dayPlanToClose = () =>
  waitFor(() => {
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });

describe('planning the day', () => {
  it('lists the proposal in order of arrival and draws it without buttons', async () => {
    const { region } = await propose();
    const proposed = within(region).getByRole('list', { name: 'Proposed stays' });
    expect(within(proposed).getAllByRole('listitem').map((item) => item.textContent)).toEqual([
      'Fulmar, berth A, 1 Mar 05:00',
      'Gannet, berth B, 1 Mar 16:45',
    ]);
    expect(within(region).getByRole('list', { name: 'Left out' })).toHaveTextContent('Long Haul');
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Gannet')).toBeInTheDocument();
    expect(within(chart).queryByRole('button')).not.toBeInTheDocument();
  });

  it('knows the names of ships that came after the board was loaded', async () => {
    const complete = harbour.board;
    harbour.board = { ...complete, calls: complete.calls.slice(1) };
    harbour.answers.set('GET /api/day-plan', () => {
      harbour.board = complete;
      return { status: 200, body: harbour.dayPlan };
    });
    const { region } = await propose();
    expect(within(region).getByText('Gannet, berth B, 1 Mar 16:45')).toBeInTheDocument();
  });

  it('accepts the whole proposal and shows the new stays', async () => {
    const { user } = await propose();
    await user.click(screen.getByRole('button', { name: 'Accept plan' }));
    await dayPlanToClose();
    expect(screen.getByRole('button', { name: 'Fulmar, berth A, 1 Mar 05:00' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Gannet, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(harbour.sent('PUT', '/api/day-plan').map(({ body }) => body)).toEqual([{ stays: [early, late] }]);
  });

  it('sends nothing when the proposal is discarded', async () => {
    const { user } = await propose();
    await user.click(screen.getByRole('button', { name: 'Discard' }));
    await dayPlanToClose();
    expect(harbour.sent('PUT', '/api/day-plan')).toHaveLength(0);
  });

  it.each([409, 422])('starts over when the harbour changed (%i)', async (status) => {
    harbour.reject('PUT', '/api/day-plan', status);
    const { user } = await propose();
    const loads = harbour.sent('GET', '/api/board').length;
    await user.click(screen.getByRole('button', { name: 'Accept plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    await dayPlanToClose();
    expect(harbour.sent('GET', '/api/board').length).toBeGreaterThan(loads);
  });

  it('keeps the proposal when accepting or asking again fails', async () => {
    harbour.reject('PUT', '/api/day-plan', 500);
    const { user } = await propose();
    await user.click(screen.getByRole('button', { name: 'Accept plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');

    harbour.reject('GET', '/api/day-plan', 500);
    await user.click(screen.getByRole('button', { name: 'Plan the day' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeInTheDocument();
  });

  it('says that it is planning until the answer comes', async () => {
    const release = harbour.hold('GET', '/api/day-plan');
    const { user } = renderBoard('/?from=2027-03-01T00:00:00Z');
    await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
    expect(screen.getByRole('status')).toHaveTextContent('Planning the day');
    release({ status: 200, body: { stays: [], leftOut: ['huge'], cost: 4320 } });
    expect(await screen.findByRole('button', { name: 'Accept plan' })).toBeDisabled();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('cannot be asked for when no call needs a plan', async () => {
    harbour.board = { ...harbour.board, calls: [] };
    renderBoard();
    await screen.findByRole('region', { name: 'Harbour chart' });
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});
