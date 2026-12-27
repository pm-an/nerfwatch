import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, fakeApi, harbour } from './fakeHarbour';
import { chart, renderBoard } from './renderBoard';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('the board', () => {
  it('draws the planned stays, the closures and the tide', async () => {
    fakeApi();
    renderBoard();

    const region = await chart();

    expect(screen.getByRole('heading', { level: 1, name: 'Slack Water' })).toBeInTheDocument();
    expect(within(region).getByRole('button', { name: 'Aurora, berth A, 1 Mar 06:00' })).toHaveTextContent('Aurora');
    expect(within(region).queryByRole('button', { name: /Tern/ })).not.toBeInTheDocument();
    expect(within(region).getByText('Dredging')).toBeInTheDocument();
    expect(within(region).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription(
      'Next high water 4.4 m at 1 Mar 06:30',
    );
  });

  it('lists the calls that need a plan', async () => {
    fakeApi();
    renderBoard();

    const waiting = await screen.findByRole('list', { name: 'Waiting' });

    expect(within(waiting).getByRole('button', { name: /Tern.*Priority 2/ })).toBeInTheDocument();
    expect(screen.getByText('Nothing here')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeEnabled();
  });

  it('cannot plan a day without calls to plan', async () => {
    fakeApi({ board: harbour([]) });
    renderBoard();

    await chart();

    expect(screen.getAllByText('Nothing here')).toHaveLength(2);
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('opens on the midnight before the earliest request that waits', async () => {
    const fake = fakeApi({ board: harbour([call('late', 'Late', { requestedArrival: '2027-03-02T13:00:00Z' })]) });
    renderBoard('/');

    expect(await screen.findByText('2 Mar 00:00 to 4 Mar 00:00 UTC')).toBeInTheDocument();
    expect(fake.sent.map((request) => request.url)).toContain(
      '/api/board?from=2027-03-02T00%3A00%3A00.000Z&to=2027-03-04T00%3A00%3A00.000Z',
    );
  });

  it('moves by a day', async () => {
    const fake = fakeApi();
    const { user } = renderBoard();
    await chart();

    await user.click(screen.getByRole('button', { name: 'Later' }));
    await user.click(screen.getByRole('button', { name: 'Later' }));
    await user.click(screen.getByRole('button', { name: 'Earlier' }));

    await waitFor(() => {
      expect(screen.getByText('2 Mar 00:00 to 4 Mar 00:00 UTC')).toBeInTheDocument();
    });
    expect(fake.sent.some((request) => request.url.includes('from=2027-03-03T00'))).toBe(true);
  });

  it('says that loading failed and tries again', async () => {
    const fake = fakeApi({ boardStatus: 500 });
    const { user } = renderBoard();
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    fake.boardStatus = 200;
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await chart()).toBeInTheDocument();
  });
});
