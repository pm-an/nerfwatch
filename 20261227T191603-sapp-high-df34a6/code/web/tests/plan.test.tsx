import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { open } from './open';
import { FakeServer, MIDNIGHT, call, heldAnswer, planned } from './server';

const address = `/?from=${MIDNIGHT}&call=aurora`;
const route = 'PUT /api/calls/aurora/plan';
const region = () => screen.findByRole('region', { name: 'Plan Aurora' });

async function openPlan() {
  const server = new FakeServer();
  server.board.calls = [call()];
  const page = open(address);
  await within(await region()).findByRole('button', { name: 'Accept suggestion' });
  return { server, ...page };
}

async function enter(user: Awaited<ReturnType<typeof openPlan>>['user'], berth: string, arrival: string) {
  await user.selectOptions(screen.getByLabelText('Berth'), berth);
  await user.clear(screen.getByLabelText('Arrival (UTC)'));
  await user.type(screen.getByLabelText('Arrival (UTC)'), arrival);
  await user.click(screen.getByRole('button', { name: 'Save plan' }));
}

describe('the suggestion', () => {
  it('is shown as text, drawn in the chart and accepted with the revision of the call', async () => {
    const { server, user } = await openPlan();
    expect(await region()).toHaveTextContent('Berth B, 1 Mar 16:45');
    const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
    expect(chart.getByText('Aurora')).toBeInTheDocument();
    expect(chart.queryByRole('button')).not.toBeInTheDocument();
    server.on(route, () => {
      server.board.calls = [planned()];
      return { status: 200, body: planned() };
    });

    await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));

    expect(await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(server.sent(route).map((request) => request.body)).toEqual([
      { berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 },
    ]);
  });

  it('says so when nothing fits', async () => {
    const server = new FakeServer();
    server.board.calls = [call()];
    server.slot = null;
    open(address);

    expect(await screen.findByText('No slot fits in the next 48 hours')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Accept suggestion' })).not.toBeInTheDocument();
  });

  it('comes with the times at which the channel is deep enough', async () => {
    await openPlan();

    expect(await region()).toHaveTextContent('1 Mar 15:45 to 1 Mar 22:00');
  });
});

describe('an own plan', () => {
  it('is sent as entered', async () => {
    const { server, user } = await openPlan();

    await enter(user, 'A', '2027-03-01 17:05');

    await waitFor(() => {
      expect(server.sent(route)[0]?.body).toEqual({ berth: 'A', arrival: '2027-03-01T17:05:00.000Z', expectedRevision: 1 });
    });
  });

  it.each(['tomorrow', '2027-03-01T17:05', '2027-02-30 10:00', '2027-03-01 25:00', '1 Mar 16:45'])(
    'is not sent with the arrival %s',
    async (arrival) => {
      const { server, user } = await openPlan();

      await enter(user, 'A', arrival);

      expect(await screen.findByText('Use the format 2027-03-01 16:45')).toBeInTheDocument();
      expect(screen.getByLabelText('Arrival (UTC)')).toBeInvalid();
      expect(server.sent(route)).toHaveLength(0);
    },
  );

  it('that breaks rules names each of them and keeps what was entered', async () => {
    const { server, user } = await openPlan();
    server.fail(route, 422, ['tide.unknown', 'berth.power']);

    await enter(user, 'A', '2027-03-09 17:05');

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('The tide is not known for the whole visit.');
    expect(alert).toHaveTextContent('The berth has no shore power.');
    expect(screen.getByLabelText('Berth')).toHaveValue('A');
    expect(screen.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-09 17:05');
  });

  it('after a change by someone else can be saved again on the new state', async () => {
    const { server, user } = await openPlan();
    server.on(route, () => {
      server.board.calls = [call({ revision: 4, priority: 5 })];
      return { status: 409, body: {} };
    });

    await enter(user, 'A', '2027-03-01 17:05');

    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call. The latest state is shown.');
    expect(screen.getByRole('button', { name: /Aurora.*Priority 5/ })).toBeInTheDocument();
    server.restore(route);
    await user.click(screen.getByRole('button', { name: 'Save plan' }));

    await waitFor(() => {
      expect(server.sent(route)[1]?.body).toEqual({ berth: 'A', arrival: '2027-03-01T17:05:00.000Z', expectedRevision: 4 });
    });
  });

  it('of a call that someone else cancelled closes and tells why', async () => {
    const { server, user } = await openPlan();
    server.on(route, () => {
      server.board.calls = [];
      return { status: 409, body: {} };
    });

    await user.click(screen.getByRole('button', { name: 'Accept suggestion' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Someone else changed this call.');
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Plan Aurora' })).not.toBeInTheDocument();
    });
  });

  it.each([500, 400, 'offline'] as const)('keeps what was entered when saving fails with %s', async (failure) => {
    const { server, user } = await openPlan();
    server.on(route, () => (failure === 'offline' ? failure : { status: failure, body: {} }));

    await enter(user, 'A', '2027-03-01 17:05');

    expect(await screen.findByRole('alert')).toHaveTextContent('The plan was not saved. Try again.');
    expect(screen.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 17:05');
  });

  it('starts only one save at a time', async () => {
    const { server, user } = await openPlan();
    const { answer, finish } = heldAnswer(planned());
    server.on(route, answer);

    await user.dblClick(screen.getByRole('button', { name: 'Accept suggestion' }));
    await user.click(screen.getByRole('button', { name: 'Save plan' }));
    finish();

    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Save plan' })).toHaveAttribute('aria-disabled', 'false');
    });
    expect(server.sent(route)).toHaveLength(1);
  });
});

it('a planned call outside the visible period opens from a link', async () => {
  const server = new FakeServer();
  server.on('GET /api/board', () => {
    const search = server.requests.at(-1)?.search;
    const isWide = Date.parse(search?.get('to') ?? '') - Date.parse(search?.get('from') ?? '') > 48 * 3_600_000;
    return { status: 200, body: { ...server.board, calls: isWide ? [planned()] : [] } };
  });
  open('/?from=2027-03-08T00:00:00Z&call=aurora');

  await region();

  expect(screen.getByLabelText('Arrival (UTC)')).toHaveValue('2027-03-01 16:45');
});
