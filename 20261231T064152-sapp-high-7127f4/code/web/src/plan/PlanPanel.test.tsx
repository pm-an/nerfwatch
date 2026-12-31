import { screen, waitFor, within } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import { json, makeCall, makePlannedCall, startFakeApi } from '../../tests/harbour';
import { renderBoard } from '../../tests/renderBoard';

afterEach(() => {
  vi.unstubAllGlobals();
});

const address = '/?from=2027-03-01T00:00:00Z&call=vega';
const arrivalField = () => screen.findByRole('textbox', { name: 'Arrival (UTC)' });

it('opens for a chosen call and puts it in the address', async () => {
  startFakeApi();
  const { router, user } = renderBoard('/?from=2027-03-01T00:00:00Z');

  await user.click(await screen.findByRole('button', { name: /Vega/ }));

  expect(await screen.findByRole('region', { name: 'Plan Vega' })).toBeVisible();
  expect(router.state.location.search).toEqual({ from: '2027-03-01T00:00:00Z', call: 'vega' });
  expect(screen.getByRole('heading', { name: 'Plan Vega' })).toHaveFocus();
});

it('shows when the water lets the ship move', async () => {
  startFakeApi();
  renderBoard(address);

  const region = within(await screen.findByRole('region', { name: 'Plan Vega' }));
  expect(region.getByText('1 Mar 03:20 to 1 Mar 09:50')).toBeVisible();
});

it('saves the suggestion with the revision of the call and shows the new stay', async () => {
  const api = startFakeApi();
  api.onPlan = () => {
    api.board.calls = [makePlannedCall()];
    return json(makePlannedCall());
  };
  const { user } = renderBoard(address);

  expect(await screen.findByText('Berth B, 1 Mar 16:45')).toBeVisible();
  await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));

  expect(await screen.findByRole('button', { name: 'Vega, berth B, 1 Mar 16:45' })).toBeVisible();
  expect(api.saves().map(({ url, body }) => [url.pathname, body])).toEqual([
    ['/api/calls/vega/plan', { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 }],
  ]);
});

it('says so when no slot fits', async () => {
  const api = startFakeApi();
  api.onSuggestion = () => json({ slot: null });
  renderBoard(address);

  expect(await screen.findByText('No slot fits in the next 48 hours')).toBeVisible();
  expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
});

it.each(['tomorrow', '2027-02-30 10:00', '2027-03-01T16:45', ''])('sends nothing for the arrival "%s"', async (text) => {
  const api = startFakeApi();
  const { user } = renderBoard(address);
  await screen.findByText('Berth B, 1 Mar 16:45');

  const field = await arrivalField();
  await user.clear(field);
  if (text) {
    await user.type(field, text);
  }
  await user.click(screen.getByRole('button', { name: 'Save plan' }));

  expect(field).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
  expect(api.saves()).toEqual([]);
});

it('names every broken rule and keeps what was entered', async () => {
  const api = startFakeApi();
  api.onPlan = () => json({ violations: ['berth.length', 'channel.busy'] }, 422);
  const { user } = renderBoard(address);
  await screen.findByText('Berth B, 1 Mar 16:45');

  await user.selectOptions(screen.getByRole('combobox', { name: 'Berth' }), 'A');
  await user.clear(await arrivalField());
  await user.type(await arrivalField(), '2027-03-01 12:00');
  await user.click(screen.getByRole('button', { name: 'Save plan' }));

  const alert = within(await screen.findByRole('alert'));
  expect(alert.getAllByRole('listitem').map((item) => item.textContent)).toEqual([
    'The berth is too short for this ship.',
    'Another ship uses the channel at that time.',
  ]);
  expect(screen.getByRole('combobox', { name: 'Berth' })).toHaveValue('A');
  expect(await arrivalField()).toHaveValue('2027-03-01 12:00');
});

it('loads the new state after a conflict, so that saving again works', async () => {
  const api = startFakeApi();
  api.onPlan = () => {
    api.board.calls = [makeCall({ revision: 5 })];
    return json({}, 409);
  };
  const { user } = renderBoard(address);
  await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
  await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));
  await waitFor(() => {
    expect(api.saves().map(({ body }) => body)).toMatchObject([{ expectedRevision: 1 }, { expectedRevision: 5 }]);
  });
});

it('still tells about the conflict when the call left the board', async () => {
  const api = startFakeApi();
  api.onPlan = () => {
    api.board.calls = [];
    return json({}, 409);
  };
  const { user } = renderBoard(address);
  await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
});

it('offers another try after any other failure', async () => {
  const api = startFakeApi();
  api.onPlan = () => Promise.reject(new TypeError('offline'));
  const { user } = renderBoard(address);
  await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
  expect(await arrivalField()).toHaveValue('2027-03-01 16:45');
});

it('starts no second save while one is on its way', async () => {
  const api = startFakeApi();
  api.onPlan = () => new Promise(() => undefined);
  const { user } = renderBoard(address);
  const accept = await screen.findByRole('button', { name: 'Accept suggestion' });

  accept.click();
  accept.click();

  await waitFor(() => {
    expect(accept).toBeDisabled();
  });
  expect(screen.getByRole('button', { name: 'Save plan' })).toBeDisabled();
  await user.type(await arrivalField(), '{Enter}');
  expect(api.saves()).toHaveLength(1);
});

it('closes and gives the focus back to the call', async () => {
  startFakeApi();
  const { router, user } = renderBoard(address);

  await user.click(await screen.findByRole('button', { name: 'Close' }));

  await waitFor(() => {
    expect(screen.queryByRole('region', { name: 'Plan Vega' })).not.toBeInTheDocument();
  });
  expect(router.state.location.search).toEqual({ from: '2027-03-01T00:00:00Z' });
  expect(screen.getByRole('button', { name: /Vega/ })).toHaveFocus();
});
