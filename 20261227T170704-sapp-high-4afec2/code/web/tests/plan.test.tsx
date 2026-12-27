import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import en from '../src/i18n/en.json';
import { FakeHarbour, json, newCall, problem } from './harbour';
import { heldBack, openBoard } from './openBoard';

const ADDRESS = '/?from=2027-03-01T00:00:00Z&call=call-aurora';
const region = () => screen.findByRole('region', { name: 'Plan Aurora' });
const arrivalField = () => screen.findByLabelText('Arrival (UTC)');

describe('choosing a call', () => {
  it('puts the call in the address and shows when the water lets it move', async () => {
    const { user, search } = openBoard(new FakeHarbour({ calls: [newCall()] }));
    await user.click(await screen.findByRole('button', { name: /Aurora/ }));
    const plan = within(await region());
    expect(search()).toEqual({ call: 'call-aurora' });
    expect(await plan.findByText('Berth B, 1 Mar 16:45')).toBeVisible();
    expect(plan.getByText('1 Mar 03:20 to 09:50')).toBeVisible();

    await user.click(plan.getByRole('button', { name: 'Close' }));
    await waitFor(() => { expect(screen.queryByRole('region', { name: 'Plan Aurora' })).toBeNull(); });
    expect(search()).toEqual({});
  });

  it('opens from a link and accepts the suggestion', async () => {
    const harbour = new FakeHarbour({ calls: [newCall()] });
    harbour.replies.set('PUT plan', () => json(harbour.plan('call-aurora', 'B', '2027-03-01T16:45:00Z')));
    const { user } = openBoard(harbour, ADDRESS);
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(harbour.sent('PUT plan')[0]?.body).toEqual({ berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 });
    expect(screen.getByRole('list', { name: 'Waiting' })).toHaveTextContent('Nothing here');
  });

  it('says when no slot fits', async () => {
    const harbour = new FakeHarbour({ calls: [newCall()] });
    harbour.slot = null;
    openBoard(harbour, ADDRESS);
    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).toBeNull();
  });

  it('says when the call is not on the board', async () => {
    openBoard(new FakeHarbour(), ADDRESS);
    expect(await screen.findByText('The chosen call is not on the board.')).toBeVisible();
  });
});

describe('planning by hand', () => {
  it.each(['tomorrow', '2027-03-01', '2027-02-30 10:00', '2027-03-01 25:00', '1 Mar 16:45'])('does not send the arrival "%s"', async (text) => {
    const harbour = new FakeHarbour({ calls: [newCall()] });
    const { user } = openBoard(harbour, ADDRESS);
    await user.type(await arrivalField(), text);
    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(await arrivalField()).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
    expect(harbour.sent('PUT plan')).toHaveLength(0);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const harbour = new FakeHarbour({ calls: [newCall()] });
    harbour.replies.set('PUT plan', () => problem(422, Object.keys(en.violations)));
    const { user } = openBoard(harbour, ADDRESS);
    await user.type(await arrivalField(), '2027-03-01 12:00');
    await user.selectOptions(screen.getByLabelText('Berth'), 'C');
    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    const alert = await screen.findByRole('alert');
    expect(within(alert).getAllByRole('listitem').map((item) => item.textContent)).toEqual(Object.values(en.violations));
    expect(await arrivalField()).toHaveValue('2027-03-01 12:00');
    expect(screen.getByLabelText('Berth')).toHaveValue('C');
    expect(harbour.sent('PUT plan')[0]?.body).toEqual({ berth: 'C', arrival: '2027-03-01T12:00:00Z', expectedRevision: 1 });
  });

  it('tells that someone else changed the call and saves on the new state', async () => {
    const harbour = new FakeHarbour({ calls: [newCall()] });
    harbour.replies.set('PUT plan', () => {
      harbour.board = { ...harbour.board, calls: [newCall({ revision: 4, priority: 5 })] };
      return problem(409);
    });
    const { user } = openBoard(harbour, ADDRESS);
    await user.type(await arrivalField(), '2027-03-01 17:00');
    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    expect(screen.getByRole('button', { name: /Aurora.*Priority 5/ })).toBeVisible();

    harbour.replies.set('PUT plan', () => json(harbour.plan('call-aurora', 'B', '2027-03-01T17:00:00Z')));
    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 17:00' })).toBeVisible();
    expect(harbour.sent('PUT plan')[1]?.body).toMatchObject({ expectedRevision: 4 });
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('still tells so when someone else cancelled the call', async () => {
    const harbour = new FakeHarbour({ calls: [newCall()] });
    harbour.replies.set('PUT plan', () => {
      harbour.board = { ...harbour.board, calls: [] };
      return problem(409);
    });
    const { user } = openBoard(harbour, ADDRESS);
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    expect(screen.queryByRole('region', { name: 'Plan Aurora' })).toBeNull();
  });

  it.each([
    ['a server error', () => problem(500)],
    ['a lost connection', () => Promise.reject(new TypeError('offline'))],
  ])('keeps what was entered after %s', async (_, reply) => {
    const harbour = new FakeHarbour({ calls: [newCall()] });
    harbour.replies.set('PUT plan', reply);
    const { user } = openBoard(harbour, ADDRESS);
    await user.type(await arrivalField(), '2027-03-01 17:00');
    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(await arrivalField()).toHaveValue('2027-03-01 17:00');
  });

  it('starts no second save while one is on its way', async () => {
    const harbour = new FakeHarbour({ calls: [newCall()] });
    const answer = heldBack();
    harbour.replies.set('PUT plan', answer.reply);
    const { user } = openBoard(harbour, ADDRESS);
    await user.type(await arrivalField(), '2027-03-01 17:00');
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    await waitFor(() => { expect(screen.getByRole('button', { name: 'Accept suggestion' })).toBeDisabled(); });
    expect(screen.getByRole('button', { name: 'Save plan' })).toBeDisabled();
    await user.type(await arrivalField(), '{Enter}');
    expect(harbour.sent('PUT plan')).toHaveLength(1);
    answer.release(problem(500));
    await waitFor(() => { expect(screen.getByRole('button', { name: 'Save plan' })).toBeEnabled(); });
  });
});
