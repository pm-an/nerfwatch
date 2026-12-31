import { screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { call, FakeApi, openBoard, planned } from './fakeApi';

const chart = () => screen.findByRole('region', { name: 'Harbour chart' });

describe('the board', () => {
  it('opens at the day of the earliest open call and shows stays, lists, closures and the tide', async () => {
    new FakeApi([
      call('1', 'Puffin', { priority: 5 }),
      planned('2', 'Nordic Tern', 'B', '2027-03-01T16:45:00Z'),
    ]);

    openBoard();

    expect(screen.queryByRole('status')).toBeNull();
    expect(await screen.findByText('1 Mar 00:00 to 3 Mar 00:00 UTC')).toBeVisible();
    expect(within(await chart()).getByRole('button', { name: 'Nordic Tern, berth B, 1 Mar 16:45' })).toBeVisible();
    expect(within(await chart()).getByText('Fog in the approach')).toBeVisible();
    expect(screen.getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription(
      'Next high water 4.4 m at 1 Mar 06:30',
    );
    expect(within(screen.getByRole('list', { name: 'Waiting' })).getByRole('button')).toHaveTextContent('PuffinPriority 5');
    expect(screen.getByRole('list', { name: 'Needs a new plan' })).toHaveTextContent('Nothing here');
  });

  it('moves by a day and keeps the start in the URL', async () => {
    const api = new FakeApi([]);
    const { user, router } = openBoard('/?from=2027-03-01T00:00:00Z');

    await user.click(await screen.findByRole('button', { name: 'Later' }));

    expect(router.state.location.search).toEqual({ from: '2027-03-02T00:00:00Z' });
    expect(await screen.findByText('2 Mar 00:00 to 4 Mar 00:00 UTC')).toBeVisible();
    expect(api.sent.at(-1)?.url).toContain('from=2027-03-02T00%3A00%3A00Z&to=2027-03-04T00%3A00%3A00Z');
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });

  it('says that the harbour could not be loaded and tries again', async () => {
    const api = new FakeApi([call('1', 'Puffin')]);
    api.on('GET /api/board', { status: 500 });
    const { user } = openBoard('/?from=2027-03-01T00:00:00Z');
    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    api.on('GET /api/board');
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await chart()).toBeVisible();
    expect(screen.queryByRole('alert')).toBeNull();
  });
});
