import { screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { answer, call, FakeApi, pendingAnswer, planned } from './fakeApi';
import { openBoard } from './openBoard';

let api: FakeApi;

beforeEach(() => {
  api = new FakeApi();
  api.calls = [call('1', 'Alba')];
});

afterEach(() => {
  vi.unstubAllGlobals();
});

const panel = () => screen.findByRole('region', { name: 'Plan Alba' });
const arrival = () => screen.getByRole('textbox', { name: 'Arrival (UTC)' });
const save = () => screen.getByRole('button', { name: 'Save plan' });

async function openAlba() {
  const page = openBoard('/?call=1');
  await screen.findByText('Berth B, 1 Mar 16:45');
  return page;
}

describe('planning one ship', () => {
  it('opens from the list, keeps the choice in the address and moves the focus there', async () => {
    const { user, search } = openBoard();
    await user.click(await screen.findByRole('button', { name: /Alba/ }));

    expect(within(await panel()).getByRole('heading', { name: 'Plan Alba' })).toHaveFocus();
    expect(search().get('call')).toBe('1');
  });

  it('shows when the channel is deep enough and draws the suggestion, not as a button', async () => {
    await openAlba();

    expect(within(await panel()).getByText('1 Mar 03:20 to 1 Mar 09:50')).toBeVisible();
    const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
    expect(chart.getByText('Alba')).toBeVisible();
    expect(chart.queryByRole('button', { name: /Alba/ })).not.toBeInTheDocument();
  });

  it('accepts the suggestion with the revision it was made for', async () => {
    const { user } = await openAlba();
    await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));

    expect(await screen.findByRole('button', { name: 'Alba, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(api.sent('PUT')).toEqual([{ berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 }]);
  });

  it('says when no slot fits', async () => {
    api.slot = null;
    openBoard('/?call=1');

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it.each(['tomorrow', '2027-02-30 10:00', '2027-03-01T16:45', '2027-03-01 25:00'])('refuses %s as an arrival and sends nothing', async (text) => {
    const { user } = await openAlba();
    await user.clear(arrival());
    await user.type(arrival(), text);
    await user.click(save());

    expect(arrival()).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
    expect(api.sent('PUT')).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    api.answerOnce('PUT /api/calls/1/plan', answer({ violations: ['berth.power', 'channel.busy'] }, 422));
    const { user } = await openAlba();
    await user.selectOptions(screen.getByRole('combobox', { name: 'Berth' }), 'A');
    await user.clear(arrival());
    await user.type(arrival(), '2027-03-01 20:00');
    await user.click(save());

    const alert = await screen.findByRole('alert');
    expect(
      within(alert)
        .getAllByRole('listitem')
        .map((rule) => rule.textContent),
    ).toEqual(['The berth has no shore power.', 'Another ship uses the channel at that time.']);
    expect(arrival()).toHaveValue('2027-03-01 20:00');
    expect(screen.getByRole('combobox', { name: 'Berth' })).toHaveValue('A');
  });

  it('shows the new state after a conflict, so that saving again works', async () => {
    api.answerOnce('PUT /api/calls/1/plan', answer({}, 409));
    const { user } = await openAlba();
    api.calls = [call('1', 'Alba', { revision: 7 })];
    await user.click(save());

    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    await user.click(save());
    expect(await screen.findByRole('button', { name: 'Alba, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(api.sent('PUT').at(-1)).toMatchObject({ expectedRevision: 7 });
  });

  it('still tells about the conflict when the call was cancelled', async () => {
    api.answerOnce('PUT /api/calls/1/plan', answer({}, 409));
    const { user } = await openAlba();
    api.calls = [];
    await user.click(save());

    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
    expect(screen.queryByRole('button', { name: 'Save plan' })).not.toBeInTheDocument();
  });

  it('keeps what was entered when saving fails', async () => {
    api.answerOnce('PUT /api/calls/1/plan', new Response('<html>', { status: 502 }));
    const { user } = await openAlba();
    await user.clear(arrival());
    await user.type(arrival(), '2027-03-01 20:00');
    await user.click(save());

    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(arrival()).toHaveValue('2027-03-01 20:00');
  });

  it('starts no second save while one is under way', async () => {
    api.dayPlan = { stays: [{ callId: '1', berth: 'A', arrival: '2027-03-01T17:00:00Z', expectedRevision: 1 }], leftOut: [], cost: 1 };
    const { promise, resolve } = pendingAnswer();
    api.answerOnce('PUT /api/calls/1/plan', promise);
    const { user } = await openAlba();
    await user.click(screen.getByRole('button', { name: 'Plan the day' }));
    await screen.findByRole('region', { name: 'Day plan' });
    await user.click(save());

    expect(save()).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
    resolve(answer(planned('1', 'Alba', 'B', '2027-03-01T16:45:00Z')));
    await waitFor(() => {
      expect(save()).toBeEnabled();
    });
  });
});
