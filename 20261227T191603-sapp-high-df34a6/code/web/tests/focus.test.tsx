import { screen, waitFor, waitForElementToBeRemoved } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { open } from './open';
import { FakeServer, call, planned } from './server';

async function openBoard() {
  const server = new FakeServer();
  server.board.calls = [call()];
  server.dayPlan = {
    stays: [{ callId: 'aurora', berth: 'B', arrival: '2027-03-01T16:45:00Z', expectedRevision: 1 }],
    leftOut: [],
    cost: 0,
  };
  const page = open();
  const entry = await screen.findByRole('button', { name: /Aurora.*Priority 1/ });
  return { server, entry, ...page };
}

const title = () => screen.getByRole('heading', { level: 1 });

describe('for a planner with a keyboard, the focus', () => {
  it('goes to the opened call and back to its entry', async () => {
    const { entry, user } = await openBoard();

    entry.focus();
    await user.keyboard('{Enter}');
    await waitFor(async () => {
      expect(await screen.findByRole('region', { name: 'Plan Aurora' })).toHaveFocus();
    });
    screen.getByRole('button', { name: 'Close' }).focus();
    await user.keyboard('{Enter}');

    await waitFor(() => {
      expect(entry).toHaveFocus();
    });
  });

  it('goes to the title when the entry has left its list', async () => {
    const { server, entry, user } = await openBoard();
    server.on('PUT /api/calls/aurora/plan', () => {
      server.board.calls = [planned()];
      return { status: 200, body: planned() };
    });
    await user.click(entry);
    await user.click(await screen.findByRole('button', { name: 'Accept suggestion' }));
    await screen.findByRole('button', { name: 'Aurora, berth B, 1 Mar 16:45' });

    await user.click(screen.getByRole('button', { name: 'Close' }));

    await waitFor(() => {
      expect(title()).toHaveFocus();
    });
  });

  it.each(['Accept plan', 'Discard'])('goes to the title after "%s"', async (name) => {
    const { user } = await openBoard();
    await user.click(screen.getByRole('button', { name: 'Plan the day' }));
    const region = await screen.findByRole('region', { name: 'Day plan' });

    await Promise.all([waitForElementToBeRemoved(region), user.click(screen.getByRole('button', { name }))]);

    expect(title()).toHaveFocus();
  });

  it('stays where the planner is when a part without it goes away', async () => {
    const { user } = await openBoard();
    await user.click(screen.getByRole('button', { name: 'Plan the day' }));
    const region = await screen.findByRole('region', { name: 'Day plan' });
    const later = screen.getByRole('button', { name: 'Later' });

    screen.getByRole('button', { name: 'Accept plan' }).click();
    later.focus();
    await waitForElementToBeRemoved(region);

    expect(later).toHaveFocus();
  });
});
