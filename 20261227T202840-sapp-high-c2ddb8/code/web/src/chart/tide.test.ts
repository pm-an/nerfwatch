import { describe, expect, it } from 'vitest';
import { highWaters, passableSpans, tideHeight, tideMarks } from './tide';

const marks = tideMarks([
  { at: '2027-03-01T06:30:00Z', height: 4.4 },
  { at: '2027-03-01T00:20:00Z', height: 0.6 },
  { at: '2027-03-01T12:45:00Z', height: 0.8 },
]);
const at = (clock: string) => Date.parse(`2027-03-01T${clock}:00Z`);
const rules = {
  validFrom: '2027-01-01T00:00:00Z',
  channelDepth: 5,
  underKeelClearance: 1,
  berthClearance: 0.3,
  turnaroundMinutes: 30,
  transitMinutes: 60,
};

describe('the tide', () => {
  it.each([
    ['06:30', 4.4],
    ['08:00', 3.912],
    ['09:40', 2.562],
  ])('is known at %s', (clock, height) => {
    expect(tideHeight(marks, at(clock))).toBeCloseTo(height, 3);
  });

  it('is unknown outside its points', () => {
    expect(tideHeight(marks, at('00:19'))).toBeNull();
    expect(tideHeight(marks, at('12:46'))).toBeNull();
  });

  it('is highest at 06:30', () => {
    expect(highWaters(marks)).toEqual([{ at: at('06:30'), height: 4.4 }]);
  });

  it('lets a deep ship pass around high water only, by the rules of the moment', () => {
    const view = { from: at('00:00'), to: at('23:00') };
    const stricter = { ...rules, validFrom: '2027-03-01T08:00:00Z', underKeelClearance: 4 };

    expect(passableSpans({ draught: 6.4 }, [rules], marks, view)).toEqual([{ from: at('03:20'), to: at('09:50') }]);
    expect(passableSpans({ draught: 6.4 }, [stricter, rules], marks, view)).toEqual([{ from: at('03:20'), to: at('07:55') }]);
    expect(passableSpans({ draught: 20 }, [rules], marks, view)).toEqual([]);
  });
});
