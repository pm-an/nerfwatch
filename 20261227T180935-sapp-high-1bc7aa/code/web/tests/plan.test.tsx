import { screen, waitFor, within } from '@testing-library/react';
import { beforeEach, describe, expect, it } from 'vitest';
import { aCall, FakeHarbour } from './fakeHarbour';
import { renderBoard } from './renderBoard';

const planPath = '/api/calls/polaris/plan';

let harbour: FakeHarbour;

beforeEach(() => {
  harbour = new FakeHarbour();
  harbour.board.calls = [aCall({ id: 'polaris', vesselName: 'Polaris', priority: 4 })];
});

async function openPlan() {
  const page = renderBoard('/?from=2027-03-01T00:00:00Z&call=polaris');
  const region = await screen.findByRole('region', { name: 'Plan Polaris' });
  await within(region).findByText('Berth B, 1 Mar 16:45');
  return { ...page, region };
}

async function enter(user: Awaited<ReturnType<typeof openPlan>>['user'], arrival: string) {
  await user.selectOptions(screen.getByLabelText('Berth'), 'A');
  await user.clear(screen.getByLabelText('Arrival (UTC)'));
  await user.type(screen.getByLabelText('Arrival (UTC)'), arrival);
  await user.click(screen.getByRole('button', { name: 'Save plan' }));
}

function expectEntered(arrival: string) {
  expect(screen.getByLabelText('Berth')).toHaveValue('A');
  expect(screen.getByLabelText('Arrival (UTC)')).toHaveValue(arrival);
}

describe('planning one call', () => {
  it('opens from the list with the keyboard and puts the call in the link', async () => {
    const { user, search } = renderBoard();
    (await screen.findByRole('button', { name: /Polaris/ })).focus();
    await user.keyboard('{Enter}');
    expect(await screen.findByRole('region', { name: 'Plan Polaris' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Plan Polaris' })).toHaveFocus();
    expect(search()).toEqual({ call: 'polaris' });
  });

  it('shows when the channel is deep enough and draws the suggestion', async () => {
    const { region } = await openPlan();
    expect(within(region).getByText('1 Mar 03:20 to 1 Mar 09:50')).toBeInTheDocument();
    const chart = screen.getByRole('region', { name: 'Harbour chart' });
    expect(within(chart).getByText('Polaris')).toBeInTheDocument();
    expect(within(chart).queryByRole('button', { name: /Polaris/ })).not.toBeInTheDocument();
  });

  it('accepts the suggestion with the revision on the screen', async () => {
    const { user } = await openPlan();
    await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));
    expect(await screen.findByRole('button', { name: 'Polaris, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(harbour.sent('PUT', planPath).map(({ body }) => body)).toEqual([{ berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 }]);
  });

  it('says when no slot fits', async () => {
    harbour.slot = null;
    renderBoard('/?call=polaris');
    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('sends nothing when the time has the wrong format', async () => {
    const { user } = await openPlan();
    await enter(user, '1 March 16:45');
    expect(screen.getByLabelText('Arrival (UTC)')).toHaveAccessibleDescription('Use the format 2027-03-01 16:45');
    expect(harbour.sent('PUT', planPath)).toHaveLength(0);
  });

  it('names every broken rule and keeps what was entered', async () => {
    harbour.reject('PUT', planPath, 422, ['berth.occupied', 'channel.busy']);
    const { user } = await openPlan();
    await enter(user, '2027-03-01 08:00');
    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The berth is taken or too close to another stay.');
    expect(alert).toHaveTextContent('Another ship uses the channel at that time.');
    expectEntered('2027-03-01 08:00');
  });

  it('shows the latest state after a conflict, so that saving again works', async () => {
    harbour.answers.set(`PUT ${planPath}`, () => {
      harbour.answers.clear();
      harbour.board = { ...harbour.board, calls: harbour.board.calls.map((call) => ({ ...call, revision: 5 })) };
      return { status: 409, body: { status: 409 } };
    });
    const { user } = await openPlan();
    await enter(user, '2027-03-01 08:00');
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    expectEntered('2027-03-01 08:00');

    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    expect(await screen.findByRole('button', { name: 'Polaris, berth A, 1 Mar 08:00' })).toBeInTheDocument();
    expect(harbour.sent('PUT', planPath).at(-1)?.body).toEqual({ berth: 'A', arrival: '2027-03-01T08:00:00Z', expectedRevision: 5 });
  });

  it('still tells about the conflict when the call was cancelled', async () => {
    harbour.answers.set(`PUT ${planPath}`, () => {
      harbour.board = { ...harbour.board, calls: [] };
      return { status: 409, body: { status: 409 } };
    });
    const { user } = await openPlan();
    await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
    expect(screen.queryByRole('region', { name: 'Plan Polaris' })).not.toBeInTheDocument();
  });

  it('keeps the entered values when saving fails', async () => {
    harbour.reject('PUT', planPath, 500);
    const { user } = await openPlan();
    await enter(user, '2027-03-01 08:00');
    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expectEntered('2027-03-01 08:00');
  });

  it('starts no second save while one is running', async () => {
    const release = harbour.hold('PUT', planPath);
    const { user } = await openPlan();
    await user.dblClick(screen.getByRole('button', { name: 'Accept suggestion' }));
    expect(screen.getByRole('button', { name: 'Save plan' })).toBeDisabled();
    expect(harbour.sent('PUT', planPath)).toHaveLength(1);

    release({ status: 500, body: {} });
    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Save plan' })).toBeEnabled();
    });
  });

  it('goes back to the list when it is closed', async () => {
    const { user, search } = await openPlan();
    await user.click(screen.getByRole('button', { name: 'Close' }));
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Plan Polaris' })).not.toBeInTheDocument();
    });
    expect(search()).toEqual({ from: '2027-03-01T00:00:00Z' });
    expect(screen.getByRole('button', { name: /Polaris/ })).toHaveFocus();
  });
});
