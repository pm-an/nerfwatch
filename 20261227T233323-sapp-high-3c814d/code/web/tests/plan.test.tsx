import { cleanup, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, fakeApi, harbour, open, planned, type Answer, type Route } from './fakeHarbour';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const slot: Route = () => ({ body: { slot: { berth: 'B', arrival: '2027-03-01T16:45:00Z' } } });

async function openCall(save: Route, revision: () => number = () => 1) {
  const sent = fakeApi({
    'GET /api/board': () => ({ body: harbour([call('w', 'Tern', { revision: revision() })]) }),
    'GET /api/calls/w/suggestion': slot,
    'PUT /api/calls/w/plan': save,
  });
  await open('/?from=2027-03-01T00:00:00Z&call=w');
  return { saves: () => sent.filter((entry) => entry.request.startsWith('PUT')).map((entry) => entry.body) };
}

async function enter(arrival: string) {
  const region = await screen.findByRole('region', { name: 'Plan Tern' });
  await userEvent.selectOptions(within(region).getByRole('combobox', { name: 'Berth' }), 'B');
  await userEvent.type(within(region).getByRole('textbox', { name: 'Arrival (UTC)' }), arrival);
  await userEvent.click(within(region).getByRole('button', { name: 'Save plan' }));
}

describe('planning one call', () => {
  it('opens when the call is chosen and shows the suggestion, also in the chart', async () => {
    fakeApi({ 'GET /api/board': () => ({ body: harbour([call('w', 'Tern')]) }), 'GET /api/calls/w/suggestion': slot });
    await open('/?from=2027-03-01T00:00:00Z');

    await userEvent.click(await screen.findByRole('button', { name: /Tern/ }));

    const region = await screen.findByRole('region', { name: 'Plan Tern' });
    expect(window.location.search).toContain('call=w');
    expect(await within(region).findByText('Berth B, 1 Mar 16:45')).toBeInTheDocument();
    expect(screen.getByRole('img', { name: 'Suggested: Tern, berth B, 1 Mar 16:45' })).toBeInTheDocument();
  });

  it('accepts the suggestion with the revision it has seen', async () => {
    const { saves } = await openCall(() => ({ body: planned('w', 'Tern', '2027-03-01T16:45:00Z') }));

    await userEvent.click(await screen.findByRole('button', { name: 'Accept suggestion' }));

    expect(saves()).toEqual([{ berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 }]);
  });

  it('says so when no slot fits', async () => {
    fakeApi({
      'GET /api/board': () => ({ body: harbour([call('w', 'Tern')]) }),
      'GET /api/calls/w/suggestion': () => ({ body: { slot: null } }),
    });
    await open('/?from=2027-03-01T00:00:00Z&call=w');

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it.each(['16:45', '2027-02-30 10:00', '2027-03-01T16:45'])('sends nothing for the arrival %s', async (arrival) => {
    const { saves } = await openCall(() => ({}));

    await enter(arrival);

    expect(screen.getByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
    expect(saves()).toEqual([]);
  });

  it('names every broken rule and keeps what was entered', async () => {
    await openCall(() => ({ status: 422, body: { violations: ['berth.length', 'channel.busy'] } }));

    await enter('2027-03-01 16:45');

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The berth is too short for this ship.');
    expect(alert).toHaveTextContent('Another ship uses the channel at that time.');
    expect(screen.getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 16:45');
    expect(screen.getByRole('combobox', { name: 'Berth' })).toHaveValue('B');
  });

  it('loads the new state after a conflict, so that saving again works', async () => {
    let revision = 1;
    const { saves } = await openCall(
      (): Answer => {
        if (revision === 1) {
          revision = 5;
          return { status: 409 };
        }

        return { body: planned('w', 'Tern', '2027-03-01T16:45:00Z') };
      },
      () => revision,
    );

    await enter('2027-03-01 16:45');
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    await userEvent.click(screen.getByRole('button', { name: 'Save plan' }));

    expect(saves()).toMatchObject([{ expectedRevision: 1 }, { expectedRevision: 5 }]);
  });

  it('keeps the values after any other failure', async () => {
    await openCall(() => ({ status: 500 }));

    await enter('2027-03-01 16:45');

    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(screen.getByRole('textbox', { name: 'Arrival (UTC)' })).toHaveValue('2027-03-01 16:45');
  });

  it('starts no second save while one is running', async () => {
    const { saves } = await openCall(() => new Promise<Answer>(() => undefined));
    await screen.findByRole('button', { name: 'Accept suggestion' });

    await enter('2027-03-01 16:45');

    expect(screen.getByRole('button', { name: 'Save plan' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Accept suggestion' })).toBeDisabled();
    expect(saves()).toHaveLength(1);
  });
});
