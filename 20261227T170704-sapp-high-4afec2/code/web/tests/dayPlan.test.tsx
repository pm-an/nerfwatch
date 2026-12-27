import { screen, waitFor, within } from '@testing-library/react';
import type { UserEvent } from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { FakeHarbour, json, newCall, problem } from './harbour';
import { heldBack, openBoard } from './openBoard';

const ADDRESS = '/?from=2027-03-01T00:00:00Z';
const later = { callId: 'call-aurora', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 };
const earlier = { callId: 'call-tern', berth: 'A', arrival: '2027-03-01T10:00:00Z', expectedRevision: 3 };

function busyHarbour(): FakeHarbour {
  const harbour = new FakeHarbour({
    calls: [
      newCall(),
      newCall({ id: 'call-tern', vesselName: 'Tern', status: 'NeedsReplan', plannedBerth: 'A', plannedArrival: '2027-03-01T08:00:00Z', revision: 3 }),
      newCall({ id: 'call-whale', vesselName: 'Whale', draught: 20 }),
    ],
  });
  harbour.dayPlan = { stays: [later, earlier], leftOut: ['call-whale'], cost: 1215 };
  return harbour;
}

async function propose(user: UserEvent) {
  await screen.findByRole('list', { name: 'Waiting' });
  await user.click(screen.getByRole('button', { name: 'Plan the day' }));
  return within(await screen.findByRole('region', { name: 'Day plan' }));
}

const entries = (list: HTMLElement) => within(list).getAllByRole('listitem').map((item) => item.textContent);

describe('the day plan', () => {
  it('cannot be asked for without open calls', async () => {
    openBoard(new FakeHarbour(), ADDRESS);
    await screen.findByRole('list', { name: 'Waiting' });
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('is shown in order of arrival, in the list and in the chart', async () => {
    const harbour = busyHarbour();
    const answer = heldBack();
    harbour.replies.set('GET day-plan', answer.reply);
    const { user } = openBoard(harbour, ADDRESS);
    await screen.findByRole('list', { name: 'Waiting' });
    await user.click(screen.getByRole('button', { name: 'Plan the day' }));
    expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
    answer.release(json(harbour.dayPlan));

    const region = within(await screen.findByRole('region', { name: 'Day plan' }));
    expect(entries(region.getByRole('list', { name: 'Proposed stays' }))).toEqual(['Tern, berth A, 1 Mar 10:00', 'Aurora, berth B, 1 Mar 16:45']);
    expect(entries(region.getByRole('list', { name: 'Left out' }))).toEqual(['Whale']);
    const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
    expect(chart.getByText('Tern')).toBeInTheDocument();
    expect(chart.getByText('Aurora')).toBeInTheDocument();
    expect(chart.queryByRole('button')).toBeNull();
    expect(screen.queryByRole('status')).toBeNull();
  });

  it('names a ship that came in after the board was loaded', async () => {
    const harbour = busyHarbour();
    const { user } = openBoard(harbour, ADDRESS);
    await screen.findByRole('list', { name: 'Waiting' });
    harbour.board = { ...harbour.board, calls: [...harbour.board.calls, newCall({ id: 'new', vesselName: 'Newcomer' })] };
    harbour.dayPlan = { stays: [{ ...later, callId: 'new' }], leftOut: [], cost: 0 };
    const region = await propose(user);
    expect(region.getByText('Newcomer, berth B, 1 Mar 16:45')).toBeVisible();
    expect(region.queryByRole('list', { name: 'Left out' })).toBeNull();
  });

  it('is saved as a whole', async () => {
    const harbour = busyHarbour();
    harbour.replies.set('PUT day-plan', () =>
      json({ calls: [later, earlier].map(({ callId, berth, arrival }) => harbour.plan(callId, berth, arrival)) }));
    const { user } = openBoard(harbour, ADDRESS);
    await user.click((await propose(user)).getByRole('button', { name: 'Accept plan' }));
    expect(await screen.findByRole('button', { name: 'Tern, berth A, 1 Mar 10:00' })).toBeVisible();
    expect(screen.getByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    await waitFor(() => { expect(screen.queryByRole('region', { name: 'Day plan' })).toBeNull(); });
    expect(harbour.sent('PUT day-plan').map(({ body }) => body)).toEqual([{ stays: [later, earlier] }]);
  });

  it('is discarded without a request', async () => {
    const harbour = busyHarbour();
    const { user } = openBoard(harbour, ADDRESS);
    await user.click((await propose(user)).getByRole('button', { name: 'Discard' }));
    await waitFor(() => { expect(screen.queryByRole('region', { name: 'Day plan' })).toBeNull(); });
    expect(harbour.sent('PUT day-plan')).toHaveLength(0);
    expect(harbour.sent('GET day-plan')).toHaveLength(1);
  });

  it('cannot be accepted without stays', async () => {
    const harbour = busyHarbour();
    harbour.dayPlan = { stays: [], leftOut: ['call-aurora', 'call-tern', 'call-whale'], cost: 0 };
    const { user } = openBoard(harbour, ADDRESS);
    expect((await propose(user)).getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });

  it.each([409, 422])('is withdrawn when the harbour changed (%i)', async (status) => {
    const harbour = busyHarbour();
    harbour.replies.set('PUT day-plan', () => {
      harbour.plan('call-aurora', 'C', '2027-03-01T18:00:00Z');
      return problem(status, ['channel.busy']);
    });
    const { user } = openBoard(harbour, ADDRESS);
    await user.click((await propose(user)).getByRole('button', { name: 'Accept plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).toBeNull();
    expect(screen.getByRole('button', { name: 'Aurora, berth C, 1 Mar 18:00' })).toBeVisible();
    await propose(user);
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('stays on the screen when saving or a new proposal fails', async () => {
    const harbour = busyHarbour();
    harbour.replies.set('PUT day-plan', () => problem(500));
    const { user } = openBoard(harbour, ADDRESS);
    const region = await propose(user);
    await user.click(region.getByRole('button', { name: 'Accept plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(region.getByText('Aurora, berth B, 1 Mar 16:45')).toBeVisible();

    harbour.replies.set('GET day-plan', () => problem(500));
    await user.click(screen.getByRole('button', { name: 'Plan the day' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(region.getByText('Aurora, berth B, 1 Mar 16:45')).toBeVisible();
  });
});
