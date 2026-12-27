import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { CallResponse } from '../src/api/schema';
import { FakeHarbour, json, plannedCall, problem, shipCall } from './fakeHarbour';
import { renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

const stayFor = ({ id, revision }: CallResponse, berth: string, arrival: string) => ({
  callId: id,
  berth,
  arrival,
  expectedRevision: revision,
});

function harbourWithProposal() {
  const [tern, eider, deep] = [shipCall('Tern'), shipCall('Eider', { status: 'NeedsReplan' }), shipCall('Deep Thought')];
  const harbour = new FakeHarbour(tern, eider, deep);
  harbour.dayPlan = {
    stays: [stayFor(tern, 'A', '2027-03-01T17:00:00Z'), stayFor(eider, 'B', '2027-03-01T16:00:00Z')],
    leftOut: [deep.id],
    cost: 1,
  };
  return harbour;
}

async function openProposal(harbour = harbourWithProposal()) {
  const board = renderBoard();
  await board.user.click(await screen.findByRole('button', { name: 'Plan the day' }));
  const region = within(await screen.findByRole('region', { name: 'Day plan' }));
  return { ...board, harbour, region };
}

const texts = (items: HTMLElement[]) => items.map((item) => item.textContent);

describe('day plan', () => {
  it('has nothing to do when no call is open', async () => {
    new FakeHarbour(plannedCall('Tern', 'A', '2027-03-01T08:00:00Z'));
    renderBoard();

    expect(await screen.findByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('lists the proposal in order of arrival and draws it without saving', async () => {
    const { harbour, region } = await openProposal();

    expect(texts(within(region.getByRole('list', { name: 'Proposed stays' })).getAllByRole('listitem'))).toEqual([
      'Eider, berth B, 1 Mar 16:00',
      'Tern, berth A, 1 Mar 17:00',
    ]);
    expect(texts(within(region.getByRole('list', { name: 'Left out' })).getAllByRole('listitem'))).toEqual(['Deep Thought']);
    const chart = within(screen.getByRole('region', { name: 'Harbour chart' }));
    expect(chart.getAllByText('proposed')).toHaveLength(2);
    expect(chart.queryByRole('button')).not.toBeInTheDocument();
    expect(harbour.sent('PUT')).toHaveLength(0);
  });

  it('names ships that arrived after the board was loaded', async () => {
    const harbour = new FakeHarbour(shipCall('Tern'));
    const late = shipCall('Latecomer');
    harbour.instead.set('GET /api/day-plan', () => {
      harbour.board.calls = [...harbour.board.calls, late];
      return json({ stays: [stayFor(late, 'A', '2027-03-01T17:00:00Z')], leftOut: [], cost: 0 });
    });

    const { region } = await openProposal(harbour);

    expect(region.getByText('Latecomer, berth A, 1 Mar 17:00')).toBeVisible();
    expect(region.queryByRole('list', { name: 'Left out' })).not.toBeInTheDocument();
  });

  it('says that it is planning until the answer comes', async () => {
    const harbour = harbourWithProposal();
    let answer: (response: Response) => void = () => undefined;
    harbour.instead.set(
      'GET /api/day-plan',
      () =>
        new Promise((resolve) => {
          answer = resolve;
        }),
    );
    const { user } = renderBoard();

    await user.click(await screen.findByRole('button', { name: 'Plan the day' }));
    expect(await screen.findByRole('status')).toHaveTextContent('Planning the day');
    answer(json(harbour.dayPlan));

    await screen.findByRole('region', { name: 'Day plan' });
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('saves the whole proposal and shows the new stays', async () => {
    const { user, harbour, region } = await openProposal();

    await user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('button', { name: 'Eider, berth B, 1 Mar 16:00' })).toBeVisible();
    expect(screen.getByRole('button', { name: 'Tern, berth A, 1 Mar 17:00' })).toBeVisible();
    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
    expect(harbour.sent('PUT').map(({ body }) => body)).toEqual([{ stays: harbour.dayPlan.stays }]);
  });

  it('sends nothing when it is discarded', async () => {
    const { user, harbour, region } = await openProposal();

    await user.click(region.getByRole('button', { name: 'Discard' }));

    await waitFor(() => {
      expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    });
    expect(harbour.sent('PUT')).toHaveLength(0);
  });

  it('cannot be accepted without stays', async () => {
    const { region } = await openProposal(new FakeHarbour(shipCall('Tern')));

    expect(region.getByRole('button', { name: 'Accept plan' })).toBeDisabled();
  });

  it.each([409, 422])('closes the proposal when the harbour changed (%i)', async (status) => {
    const { user, harbour, region } = await openProposal();
    harbour.instead.set('PUT /api/day-plan', () => {
      harbour.board.calls = [shipCall('Newcomer')];
      return problem(status);
    });

    await user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour changed. Plan the day again.');
    expect(screen.queryByRole('region', { name: 'Day plan' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Newcomer/ })).toBeVisible();
  });

  it('keeps the proposal when saving fails for another reason', async () => {
    const { user, harbour, region } = await openProposal();
    harbour.instead.set('PUT /api/day-plan', () => problem(500));

    await user.click(region.getByRole('button', { name: 'Accept plan' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
    expect(region.getByRole('button', { name: 'Accept plan' })).toBeEnabled();
  });

  it('tells when no proposal could be made', async () => {
    const harbour = harbourWithProposal();
    harbour.instead.set('GET /api/day-plan', () => problem(500));
    const { user } = renderBoard();

    await user.click(await screen.findByRole('button', { name: 'Plan the day' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('The day plan failed. Try again.');
  });
});
