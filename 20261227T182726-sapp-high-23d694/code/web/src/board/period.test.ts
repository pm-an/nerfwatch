import { describe, expect, it } from 'vitest';
import { makeCall } from '../../tests/fakeHarbour';
import { dayMs } from '../time/time';
import { defaultFrom, movePeriod, periodFrom, toRequest, widePeriod } from './period';

const now = Date.parse('2027-02-27T09:30:00Z');

describe('the period', () => {
  it('starts today when no call needs a place', () => {
    expect(defaultFrom([], now)).toBe(Date.parse('2027-02-27T00:00:00Z'));
  });

  it('starts at midnight itself for a call that asks for midnight', () => {
    expect(defaultFrom([makeCall({ requestedArrival: '2027-03-01T00:00:00Z' })], now)).toBe(Date.parse('2027-03-01T00:00:00Z'));
  });

  it('never asks the API for a time it cannot know', () => {
    const last = periodFrom(Date.parse('9999-12-31T00:00:00Z'));

    expect(toRequest(movePeriod(last, 1)).to).toBe('9999-12-31T23:59:59.000Z');
    expect(toRequest(movePeriod(periodFrom(Date.parse('0001-01-01T00:00:00Z')), -1)).from).toBe('0001-01-01T00:00:00.000Z');
  });

  it('is widened to the longest one the API allows', () => {
    const period = periodFrom(now);
    const wide = widePeriod(period);

    expect(wide.to - wide.from).toBe(31 * dayMs);
    expect(wide.from < period.from && period.to < wide.to).toBe(true);
  });
});
