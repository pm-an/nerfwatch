import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { answer, FakeApi, makeCall } from './fakeApi';
import { linkValue, openBoard } from './openBoard';

const link = '?from=2027-03-01T00:00:00Z&call=c1';
const findRegion = () => screen.findByRole('region', { name: 'Plan Aurora' });
const arrivalField = () => screen.getByRole('textbox', { name: 'Arrival (UTC)' });

describe('planning a call', () => {
  it('opens from the list, puts the call in the link and moves the focus along', async () => {
    new FakeApi([makeCall()]);
    const user = openBoard();
    await user.click(await screen.findByRole('button', { name: /Aurora/ }));
    const region = within(await findRegion());
    expect(await region.findByText('Berth B, 1 Mar 16:45')).toBeVisible();
    expect(region.getByText('1 Mar 03:20 to 1 Mar 09:50')).toBeVisible();
    expect(region.getByRole('heading', { name: 'Plan Aurora' })).toHaveFocus();
    expect(linkValue('call')).toBe('c1');
  });

  it('accepts the suggestion once, however often it is clicked', async () => {
    const api = new FakeApi([makeCall()]);
    let finish: () => void = () => undefined;
    api.onSaveCall = () =>
      new Promise((resolve) => {
        finish = () => {
          resolve(api.plan('c1', 'B', '2027-03-01T16:45:00Z'));
        };
      });
    const user = openBoard(link);
    await user.dblClick(await screen.findByRole('button', { name: 'Accept suggestion' }));
    expect(screen.getByRole('button', { name: 'Save plan' })).toBeDisabled();
    finish();
    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(api.saves.map(({ path, body }) => ({ path, body }))).toEqual([
      { path: '/api/calls/c1/plan', body: { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 } },
    ]);
  });

  it('has nothing to accept when no slot fits', async () => {
    const api = new FakeApi([makeCall()]);
    api.slot = null;
    openBoard(link);
    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('refuses a time in the wrong format without sending it', async () => {
    const api = new FakeApi([makeCall()]);
    const user = openBoard(link);
    await findRegion();
    await user.clear(arrivalField());
    await user.type(arrivalField(), 'tomorrow');
    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(arrivalField()).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
    expect(api.saves).toHaveLength(0);
  });

  it('names every broken rule and keeps what was entered', async () => {
    const api = new FakeApi([makeCall()]);
    api.onSaveCall = () => answer(422, { violations: ['berth.occupied', 'channel.busy'] });
    const user = openBoard(link);
    await findRegion();
    await user.selectOptions(screen.getByRole('combobox', { name: 'Berth' }), 'A');
    await user.clear(arrivalField());
    await user.type(arrivalField(), '2027-03-01 20:15{Enter}');
    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(alert).toHaveTextContent('Another ship uses the channel at that time.');
    expect(screen.getByRole('combobox', { name: 'Berth' })).toHaveValue('A');
    expect(arrivalField()).toHaveValue('2027-03-01 20:15');
    expect(api.saves[0]?.body).toEqual({ berth: 'A', arrival: '2027-03-01T20:15:00Z', expectedRevision: 1 });
  });

  it('shows the latest state after a conflict, so that saving again works', async () => {
    const api = new FakeApi([makeCall()]);
    api.onSaveCall = () => {
      api.update('c1', { revision: 7, priority: 5 });
      return answer(409);
    };
    const user = openBoard(link);
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    expect(screen.getByRole('button', { name: /Aurora.*Priority 5/ })).toBeVisible();
    api.onSaveCall = () => api.plan('c1', 'B', '2027-03-01T16:45:00Z');
    await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));
    await waitFor(() => {
      expect(api.saves[1]?.body).toMatchObject({ expectedRevision: 7 });
    });
  });

  it('still tells about the conflict when the call is gone', async () => {
    const api = new FakeApi([makeCall()]);
    api.onSaveCall = () => {
      api.board = { ...api.board, calls: [] };
      return answer(409);
    };
    const user = openBoard(link);
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
    expect(screen.queryByRole('region', { name: 'Plan Aurora' })).not.toBeInTheDocument();
  });

  it('keeps what was entered after any other failure', async () => {
    const api = new FakeApi([makeCall()]);
    api.onSaveCall = () => Promise.reject(new TypeError('offline'));
    const user = openBoard(link);
    await findRegion();
    await user.clear(arrivalField());
    await user.type(arrivalField(), '2027-03-01 20:15');
    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(arrivalField()).toHaveValue('2027-03-01 20:15');
  });
});
