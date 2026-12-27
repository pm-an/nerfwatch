import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import { answer, FakeApi, makeCall } from './fakeApi';
import { openBoard } from './openBoard';

const stays = [
  { callId: 'c2', berth: 'A', arrival: '2027-03-01T17:45:00Z', expectedRevision: 4 },
  { callId: 'c1', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
];

let api: FakeApi;

beforeEach(() => {
  api = new FakeApi([makeCall(), makeCall({ id: 'c2', vesselName: 'Meridian', revision: 4 }), makeCall({ id: 'c3', vesselName: 'Hopeless' })]);
  api.dayPlan = { stays, leftOut: ['c3'], cost: 1 };
});

async function askForPlan() {
  const user = openBoard('?from=2027-03-01T00:00:00Z');
  await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  return user;
}

async function openProposal() {
  const user = await askForPlan();
  await screen.findByRole('region', { name: 'Day plan' });
  return user;
}

describe('the day plan', () => {
  it('tells that it plans, then shows the stays in order of arrival and who is left out', async () => {
    let finish: (response: Response) => void = () => undefined;
    api.onPropose = () =>
      new Promise((resolve) => {
        finish = resolve;
      });
    await askForPlan();
    expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
    api.board = { ...api.board, calls: [...api.board.calls, makeCall({ id: 'c4', vesselName: 'Newcomer' })] };
    finish(answer(200, { ...api.dayPlan, leftOut: ['c3', 'c4'] }));

    const region = within(await screen.findByRole('region', { name: 'Day plan' }));
    const texts = (name: string) =>
      within(region.getByRole('list', { name }))
        .getAllByRole('listitem')
        .map((item) => item.textContent);
    expect(texts('Proposed stays')).toEqual(['Aurora, berth B, 1 Mar 16:45', 'Meridian, berth A, 1 Mar 17:45']);
    expect(texts('Left out')).toEqual(['Hopeless', 'Newcomer']);
    const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
    expect(chart.getByText('Meridian')).toBeVisible();
    expect(chart.queryByRole('button')).not.toBeInTheDocument();
  });

  it('saves the whole plan and shows the new stays', async () => {
    api.onSaveDay = () => {
      stays.forEach(({ callId, berth, arrival }) => api.plan(callId, berth, arrival));
      return answer(200, { calls: [] });
    };
    const user = await openProposal();
    await user.click(screen.getByRole('button', { name: 'Accept plan' }));
    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
    expect(api.saves.map(({ body }) => body)).toEqual([{ stays }]);
  });

  it('discards without sending anything and gives the focus back', async () => {
    const user = await openProposal();
    await user.click(screen.getByRole('button', { name: 'Discard' }));
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Plan the day' })).toHaveFocus();
    expect(api.saves).toHaveLength(0);
  });

  it.each([409, 422])('closes and asks to plan again when the harbour changed (%i)', async (status) => {
    api.onSaveDay = () => answer(status);
    const user = await openProposal();
    const loads = () => api.sent.filter(({ path }) => path === '/api/board').length;
    const before = loads();
    await user.click(screen.getByRole('button', { name: 'Accept plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(loads()).toBeGreaterThan(before);
  });

  it('tells that planning failed', async () => {
    api.onPropose = () => answer(500);
    await askForPlan();
    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  });

  it('keeps the proposal when it cannot be saved', async () => {
    const user = await openProposal();
    await user.click(screen.getByRole('button', { name: 'Accept plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(screen.getByRole('region', { name: 'Day plan' })).toBeVisible();
  });

  it('cannot accept a plan without stays', async () => {
    api.dayPlan = { stays: [], leftOut: ['c1', 'c2', 'c3'], cost: 1 };
    await openProposal();
    expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });
});
