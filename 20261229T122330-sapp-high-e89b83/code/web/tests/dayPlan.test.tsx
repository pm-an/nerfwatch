import { screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { DayPlanResponse } from '../src/api/schema';
import { answer, call, FakeApi, pendingAnswer, planned } from './fakeApi';
import { openBoard } from './openBoard';

const proposal: DayPlanResponse = {
  stays: [
    { callId: '2', berth: 'A', arrival: '2027-03-01T20:00:00Z', expectedRevision: 4 },
    { callId: '1', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
  ],
  leftOut: ['3'],
  cost: 13_000,
};

let api: FakeApi;

beforeEach(() => {
  api = new FakeApi();
  api.calls = [call('1', 'Alba'), call('2', 'Brita', { status: 'NeedsReplan', revision: 4 }), call('3', 'Cargo')];
  api.dayPlan = proposal;
});

afterEach(() => {
  vi.unstubAllGlobals();
});

const region = () => screen.findByRole('region', { name: 'Day plan' });
const planTheDay = () => screen.getByRole('button', { name: 'Plan the day' });

async function openLoaded(address?: string) {
  const page = openBoard(address);
  await screen.findByRole('list', { name: 'Waiting' });
  return page;
}

async function propose() {
  const page = await openLoaded();
  await page.user.click(planTheDay());
  await region();
  return page;
}

describe('planning the day', () => {
  it('cannot start when no ship needs a place', async () => {
    api.calls = [planned('1', 'Alba', 'A', '2027-03-01T08:00:00Z')];
    await openLoaded('/?from=2027-03-01T00:00:00Z');

    expect(planTheDay()).toBeDisabled();
  });

  it('says that it is planning until the proposal is there', async () => {
    const { promise, resolve } = pendingAnswer();
    api.answerOnce('GET /api/day-plan', promise);
    const { user } = await openLoaded();
    await user.click(planTheDay());

    expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
    resolve(answer(proposal));
    await region();
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('lists the stays in order of arrival, names who is left out and draws the stays', async () => {
    await propose();

    const plan = within(await region());
    const stays = within(plan.getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
    expect(stays.map((stay) => stay.textContent)).toEqual(['Alba, berth B, 1 Mar 16:45', 'Brita, berth A, 1 Mar 20:00']);
    expect(within(plan.getByRole('list', { name: 'Left out' })).getByText('Cargo')).toBeVisible();
    expect(within(screen.getByRole('region', { name: 'Harbour chart' })).getByText('Brita')).toBeVisible();
  });

  it('names a ship that came after the board was loaded', async () => {
    const { user } = await openLoaded();
    api.calls = [...api.calls, call('4', 'Dolfijn')];
    api.dayPlan = { stays: [{ callId: '4', berth: 'A', arrival: '2027-03-01T10:00:00Z', expectedRevision: 1 }], leftOut: [], cost: 0 };
    await user.click(planTheDay());

    expect(await screen.findByText('Dolfijn, berth A, 1 Mar 10:00')).toBeVisible();
    expect(screen.queryByRole('list', { name: 'Left out' })).not.toBeInTheDocument();
  });

  it('saves the whole proposal and shows the new stays', async () => {
    const { user } = await propose();
    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('button', { name: 'Brita, berth A, 1 Mar 20:00' })).toBeVisible();
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(api.sent('PUT')).toEqual([{ stays: proposal.stays }]);
  });

  it('sends nothing when the proposal is discarded', async () => {
    const { user } = await propose();
    await user.click(screen.getByRole('button', { name: 'Discard' }));

    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(api.sent('PUT')).toEqual([]);
  });

  it('has nothing to accept without a stay', async () => {
    api.dayPlan = { stays: [], leftOut: ['1', '2', '3'], cost: 38_880 };
    await propose();

    expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });

  it.each([409, 422])('closes the proposal when the harbour changed (%i)', async (status) => {
    api.answerOnce('PUT /api/day-plan', answer({}, status));
    const { user } = await propose();
    api.calls = [call('3', 'Cargo')];
    await user.click(screen.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Alba/ })).not.toBeInTheDocument();
  });

  it.each([
    ['GET /api/day-plan', 'Plan the day'],
    ['PUT /api/day-plan', 'Accept plan'],
  ])('keeps the proposal on the screen when %s fails', async (request, button) => {
    const { user } = await propose();
    api.answerOnce(request, answer({}, 500));
    await user.click(screen.getByRole('button', { name: button }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Accept plan' })).toBeEnabled();
    });
  });
});
