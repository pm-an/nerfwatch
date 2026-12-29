import { cleanup, screen, within } from '@testing-library/react';
import { afterEach, expect, test, vi } from 'vitest';
import { call, fakeApi, harbour } from './fakeApi';
import { renderApp } from './renderApp';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const planned = call({
  id: 'p',
  vesselName: 'Planned Petrel',
  status: 'Planned',
  plannedBerth: 'A',
  plannedArrival: '2027-03-01T16:45:00Z',
});
const waiting = call({ id: 'w', vesselName: 'Waiting Wren', priority: 4 });

test('opens on the day of the first ship still to plan and shows the harbour', async () => {
  const api = fakeApi({ 'GET /api/board': () => ({ body: harbour([planned, waiting]) }) });

  renderApp();

  expect(await screen.findByRole('status')).toHaveTextContent('Loading the harbour');
  const chart = await screen.findByRole('region', { name: 'Harbour chart' });
  expect(within(chart).getByRole('button', { name: 'Planned Petrel, berth A, 1 Mar 16:45' })).toBeVisible();
  expect(within(chart).getByText('Dense fog')).toBeVisible();
  const tide = within(chart).getByRole('img', { name: 'Tide height' });
  expect(tide).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
  expect(screen.getByRole('list', { name: 'Waiting' })).toHaveTextContent('Waiting WrenPriority 4');
  expect(screen.getByRole('list', { name: 'Needs a new plan' })).toHaveTextContent('Nothing here');
  expect(api.requests.at(-1)?.path).toBe('/api/board?from=2027-03-01T00%3A00%3A00.000Z&to=2027-03-03T00%3A00%3A00.000Z');
});

test('moves by a day and keeps the start in the address', async () => {
  const api = fakeApi({ 'GET /api/board': () => ({ body: harbour([]) }) });
  const { router, user } = renderApp('/?from=2027-03-01T00:00:00.000Z');
  await screen.findByRole('region', { name: 'Harbour chart' });

  await user.click(screen.getByRole('button', { name: 'Later' }));

  await vi.waitFor(() => {
    expect(api.requests.at(-1)?.path).toContain('from=2027-03-02T00');
  });
  expect(router.state.location.search).toEqual({ from: '2027-03-02T00:00:00.000Z' });
});

test('says when the harbour cannot be loaded and tries again', async () => {
  let failures = 1;
  fakeApi({
    'GET /api/board': () => (failures-- > 0 ? { status: 500, body: {} } : { body: harbour([]) }),
  });
  const { user } = renderApp('/?from=2027-03-01T00:00:00Z');

  expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');
  await user.click(screen.getByRole('button', { name: 'Try again' }));

  expect(await screen.findByRole('region', { name: 'Harbour chart' })).toBeVisible();
  expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
});
