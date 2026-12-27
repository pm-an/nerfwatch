import { describe, expect, it } from 'vitest';
import { CHART_HOURS, CHART_WIDTH, placeOnLanes, textWidth, type Named } from './lanes';

const WIDEST = 26;
const HOUR = CHART_WIDTH / CHART_HOURS;

const extents = (items: Named[]) =>
  placeOnLanes(items, WIDEST).map((lane) =>
    lane.map(({ item, start, width }) => ({ from: start, to: Math.max(item.to, start + width / HOUR) })),
  );

const crowd = Array.from({ length: 12 }, (_, index) => ({
  from: index * 4,
  to: index * 4 + 2.5,
  text: `Ship with a name of ${'x'.repeat(index)}`,
}));

describe('placing names on lanes', () => {
  it('never lets two names or bars on a lane touch', () => {
    for (const lane of extents(crowd)) {
      lane.slice(1).forEach((place, index) => {
        expect(place.from).toBeGreaterThan(lane[index]?.to ?? 0);
      });
    }
  });

  it('keeps every name within the chart', () => {
    const places = extents([...crowd, { from: 47.5, to: 48, text: 'W'.repeat(30) }]).flat();

    expect(places).toHaveLength(13);
    expect(Math.min(...places.map(({ from }) => from))).toBeGreaterThanOrEqual(0);
    expect(Math.max(...places.map(({ to }) => to))).toBeLessThanOrEqual(CHART_HOURS);
  });

  it('uses one lane when there is room', () => {
    const items = [
      { from: 0, to: 3, text: 'Hav' },
      { from: 10, to: 12, text: 'Maren' },
    ];

    expect(extents(items)).toHaveLength(1);
  });

  it('gives wide letters more room', () => {
    expect(textWidth('WWW')).toBeGreaterThan(textWidth('aaa'));
    expect(textWidth('aaa')).toBeGreaterThan(textWidth('iii'));
  });
});
