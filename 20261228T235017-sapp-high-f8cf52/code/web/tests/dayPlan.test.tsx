import { cleanup, screen, within } from '@testing-library/react';
import { afterEach, expect, test, vi } from 'vitest';
import { call, fakeApi, harbour } from './fakeApi';
import { renderApp } from './renderApp';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const calls = [call({ id: 'w', vesselName: 'Wren' }), call({ id: 't', vesselName: 'Tern' }), call({ id: 'h', vesselName: 'Hulk' })];
const stays = [
  { callId: 't', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
  { callId: 'w', berth: 'A', arrival: '2027-03-01T06:00:00Z', expectedRevision: 1 },
];

function api(save: { status?: number; body: unknown }) {
  return fakeApi({
    'GET /api/board': () => ({ body: harbour(calls) }),
    'GET /api/day-plan': () => ({ body: { stays, leftOut: ['h'], cost: 4965 } }),
    'PUT /api/day-plan': () => save,
  });
}

async function propose() {
  const app = renderApp('/?from=2027-03-01T00:00:00Z');
  await app.user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  const region = await screen.findByRole('region', { name: 'Day plan' });
  return { ...app, region: within(region) };
}

test('previews the proposal in order of arrival, apart from planned stays', async () => {
  api({ body: { calls: [] } });
  const { region } = await propose();

  const proposed = within(region.getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem');
  expect(proposed.map((item) => item.textContent)).toEqual([
    'Wren, berth A, 1 Mar 06:00',
    'Tern, berth B, 1 Mar 16:45',
  ]);
  expect(region.getByRole('list', { name: 'Left out' })).toHaveTextContent('Hulk');
  const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
  expect(chart.getByText('Tern')).toBeVisible();
  expect(chart.queryByRole('button', { name: /Tern/ })).not.toBeInTheDocument();
});

test('saves the whole proposal and closes it', async () => {
  const fake = api({ body: { calls: [] } });
  const { region, user } = await propose();

  await user.click(region.getByRole('button', { name: 'Accept plan' }));

  await vi.waitFor(() => {
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  });
  expect(fake.sent('PUT').map((request) => request.body)).toEqual([{ stays }]);
});

test('discards without sending anything', async () => {
  const fake = api({ body: { calls: [] } });
  const { region, user } = await propose();

  await user.click(region.getByRole('button', { name: 'Discard' }));

  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
  expect(fake.sent('PUT')).toEqual([]);
});

test('asks to plan again when the harbour changed', async () => {
  api({ status: 409, body: {} });
  const { region, user } = await propose();

  await user.click(region.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
  expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
});

test('keeps the proposal when saving it fails', async () => {
  api({ status: 500, body: {} });
  const { region, user } = await propose();

  await user.click(region.getByRole('button', { name: 'Accept plan' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  expect(screen.getByRole('region', { name: 'Day plan' })).toBeVisible();
});
