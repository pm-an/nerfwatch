import { cleanup, screen, within } from '@testing-library/react';
import { afterEach, expect, test, vi } from 'vitest';
import { call, fakeApi, harbour, type Request } from './fakeApi';
import { renderApp } from './renderApp';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const wren = call({ id: 'w', vesselName: 'Wren' });
const slot = { berth: 'B', arrival: '2027-03-01T16:45:00Z' };

function api(put: (request: Request) => { status?: number; body: unknown }, board = () => harbour([wren])) {
  return fakeApi({
    'GET /api/board': () => ({ body: board() }),
    'GET /api/calls/w/suggestion': () => ({ body: { slot } }),
    'PUT /api/calls/w/plan': put,
  });
}

async function openPlan() {
  const app = renderApp('/?call=w&from=2027-03-01T00:00:00Z');
  const panel = await screen.findByRole('region', { name: 'Plan Wren' });
  await within(panel).findByText('Berth B, 1 Mar 16:45');
  return { ...app, panel: within(panel) };
}

test('opens a chosen call from the list and puts it in the address', async () => {
  api(() => ({ body: wren }));
  const { router, user } = renderApp('/?from=2027-03-01T00:00:00Z');

  await user.click(await screen.findByRole('button', { name: /Wren.*Priority 1/ }));

  expect(await screen.findByRole('region', { name: 'Plan Wren' })).toBeVisible();
  expect(router.state.location.search).toMatchObject({ call: 'w' });
});

test('saves the suggestion with the revision that was shown', async () => {
  const fake = api(() => ({ body: { ...wren, revision: 2 } }));
  const { panel, user } = await openPlan();

  await user.click(panel.getByRole('button', { name: 'Accept suggestion' }));

  expect(fake.sent('PUT').map((request) => request.body)).toEqual([{ ...slot, expectedRevision: 1 }]);
});

test('sends nothing for a time in the wrong format', async () => {
  const fake = api(() => ({ body: wren }));
  const { panel, user } = await openPlan();
  const arrival = panel.getByRole('textbox', { name: 'Arrival (UTC)' });

  await user.clear(arrival);
  await user.type(arrival, '1 March 16:45');
  await user.click(panel.getByRole('button', { name: 'Save plan' }));

  expect(panel.getByText('Use the format 2027-03-01 16:45')).toBeVisible();
  expect(fake.sent('PUT')).toEqual([]);
});

test('names every broken rule and keeps what was entered', async () => {
  const fake = api(() => ({ status: 422, body: { violations: ['berth.length', 'channel.busy'] } }));
  const { panel, user } = await openPlan();
  const arrival = panel.getByRole('textbox', { name: 'Arrival (UTC)' });
  await user.selectOptions(panel.getByRole('combobox', { name: 'Berth' }), 'A');
  await user.clear(arrival);
  await user.type(arrival, '2027-03-01 07:15');

  await user.click(panel.getByRole('button', { name: 'Save plan' }));

  const alert = await panel.findByRole('alert');
  expect(alert).toHaveTextContent('The berth is too short for this ship.');
  expect(alert).toHaveTextContent('Another ship uses the channel at that time.');
  expect(arrival).toHaveValue('2027-03-01 07:15');
  expect(panel.getByRole('combobox', { name: 'Berth' })).toHaveValue('A');
  expect(fake.sent('PUT')[0]?.body).toMatchObject({ berth: 'A', arrival: '2027-03-01T07:15:00.000Z' });
});

test('loads the new state after a conflict, so that saving again works', async () => {
  let revision = 1;
  const fake = api(
    () => {
      if (revision === 1) {
        revision = 2;
        return { status: 409, body: {} };
      }
      return { body: { ...wren, revision: 3 } };
    },
    () => harbour([{ ...wren, revision }]),
  );
  const { panel, user } = await openPlan();

  await user.click(panel.getByRole('button', { name: 'Save plan' }));
  expect(await panel.findByRole('alert')).toHaveTextContent(
    'Someone else changed this call. The latest state is shown.',
  );
  await user.click(panel.getByRole('button', { name: 'Save plan' }));

  expect(fake.sent('PUT').map((request) => request.body)).toMatchObject([
    { expectedRevision: 1 },
    { expectedRevision: 2 },
  ]);
});

test('keeps the entered values when saving fails for another reason', async () => {
  api(() => ({ status: 500, body: {} }));
  const { panel, user } = await openPlan();

  await user.click(panel.getByRole('button', { name: 'Save plan' }));

  expect(await panel.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
  expect(panel.getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 16:45');
});

test('offers nothing to accept without a slot', async () => {
  fakeApi({
    'GET /api/board': () => ({ body: harbour([wren]) }),
    'GET /api/calls/w/suggestion': () => ({ body: { slot: null } }),
  });
  renderApp('/?call=w&from=2027-03-01T00:00:00Z');

  expect(await screen.findByText('No slot fits in the next 48 hours')).toBeVisible();
  expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
});
