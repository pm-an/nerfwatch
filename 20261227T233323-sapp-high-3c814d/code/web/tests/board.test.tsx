import { cleanup, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { call, fakeApi, harbour, open, planned } from './fakeHarbour';

const START = '/?from=2027-03-01T00:00:00Z';

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe('the board', () => {
  it('says it is loading, then shows planned stays, closures, the tide and the open calls', async () => {
    const body = harbour([
      planned('p', 'Skua', '2027-03-01T16:45:00Z'),
      call('w', 'Tern'),
      call('r', 'Puffin', { status: 'NeedsReplan' }),
    ]);
    let arrive: () => void = () => undefined;
    const held = new Promise<void>((resolve) => (arrive = resolve));
    fakeApi({ 'GET /api/board': () => held.then(() => ({ body })) });
    await open(START);

    expect(await screen.findByText('Loading the harbour')).toBeInTheDocument();
    arrive();
    const chart = await screen.findByRole('region', { name: 'Harbour chart' });
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Slack Water');
    expect(within(chart).getByRole('button', { name: 'Skua, berth B, 1 Mar 16:45' })).toBeInTheDocument();
    expect(within(chart).getByText('Dredging')).toBeInTheDocument();
    expect(within(chart).getByRole('img', { name: 'Tide height' })).toHaveAccessibleDescription('Next high water 4.4 m at 1 Mar 06:30');
    expect(within(screen.getByRole('list', { name: 'Waiting' })).getByRole('button', { name: /Tern.*Priority 2/ })).toBeInTheDocument();
    expect(within(screen.getByRole('list', { name: 'Needs a new plan' })).getByRole('button', { name: /Puffin/ })).toBeInTheDocument();
  });

  it('starts at midnight before the earliest open call and moves by a day', async () => {
    const sent = fakeApi({
      'GET /api/board': () => ({
        body: harbour([call('w', 'Tern', { requestedArrival: '2027-03-05T13:00:00Z' })]),
      }),
    });
    await open('/');

    expect(await screen.findByText('5 Mar 00:00 to 7 Mar 00:00 UTC')).toBeInTheDocument();

    await userEvent.click(screen.getByRole('button', { name: 'Later' }));

    expect(await screen.findByText('6 Mar 00:00 to 8 Mar 00:00 UTC')).toBeInTheDocument();
    expect(window.location.search).toContain('from=2027-03-06');
    expect(sent.at(-1)?.request).toContain('from=2027-03-06T00%3A00%3A00.000Z&to=2027-03-08T00%3A00%3A00.000Z');
  });

  it('shows a failure and loads again on request', async () => {
    let healthy = false;
    fakeApi({ 'GET /api/board': () => (healthy ? { body: harbour([]) } : { status: 500 }) });
    await open(START);

    expect(await screen.findByRole('alert')).toHaveTextContent('The harbour could not be loaded.');

    healthy = true;
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('list', { name: 'Waiting' })).toHaveTextContent('Nothing here');
    expect(screen.getByRole('button', { name: 'Plan the day' })).toBeDisabled();
  });
});
