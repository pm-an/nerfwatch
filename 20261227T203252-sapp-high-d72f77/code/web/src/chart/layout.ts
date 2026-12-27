import { hour, type Period } from '../time';

/** The chart is never narrower than this, in rem. Below it, the chart scrolls sideways. */
export const chartWidth = 54;
const longestLabel = 24;
// No character of the small type is wider than this, so a name never needs more room than reckoned.
const characterWidth = 0.8125;
const narrowestBar = 1.5;
const laneGap = 0.5;

export const labelWidth = `${String(longestLabel)}rem`;

export interface Bar {
  key: string;
  callId: string;
  name: string;
  berth: string;
  arrival: number;
  departure: number;
  transit: number;
  kind: 'planned' | 'suggestion' | 'proposal';
}

export interface PlacedBar extends Bar {
  /** Start and end of the stay as fractions of the period, kept inside it. */
  left: number;
  right: number;
  /** Whether the name starts where the bar starts, or ends where it ends. */
  labelFromLeft: boolean;
}

export const fraction = (time: number, period: Period) => (time - period.from) / (period.to - period.from);

export const inside = (value: number) => Math.min(1, Math.max(0, value));

export const percent = (value: number) => `${String(Math.round(value * 100_000) / 1000)}%`;

/** The stretch between two moments as a position and width in the chart. */
export const span = (from: number, to: number, period: Period) => {
  const left = inside(fraction(from, period));
  return { left: percent(left), width: percent(inside(fraction(to, period)) - left) };
};

export const isInView = (bar: Bar, period: Period) => bar.arrival - bar.transit < period.to && bar.departure + bar.transit > period.from;

/** Works out the room a bar and its name take in the narrowest chart, in rem. */
const place = (bar: Bar, period: Period) => {
  const left = inside(fraction(bar.arrival, period));
  const right = inside(fraction(bar.departure, period));
  const label = Math.min(longestLabel, bar.name.length * characterWidth);
  const labelFromLeft = left * chartWidth + label <= chartWidth;
  const barStart = Math.min(left * chartWidth, chartWidth - narrowestBar);
  const barEnd = Math.max(right * chartWidth, barStart + narrowestBar);
  return {
    bar: { ...bar, left, right, labelFromLeft },
    from: labelFromLeft ? barStart : Math.min(barStart, right * chartWidth - label),
    to: labelFromLeft ? Math.max(barEnd, left * chartWidth + label) : barEnd,
  };
};

/** Puts the bars of one berth into as few lanes as keep every name and bar apart. */
export const toLanes = (bars: readonly Bar[], period: Period): PlacedBar[][] => {
  const lanes: { end: number; bars: PlacedBar[] }[] = [];
  for (const item of bars.map((bar) => place(bar, period)).sort((a, b) => a.from - b.from)) {
    const lane = lanes.find((candidate) => candidate.end + laneGap <= item.from);
    if (lane) {
      lane.end = item.to;
      lane.bars.push(item.bar);
    } else {
      lanes.push({ end: item.to, bars: [item.bar] });
    }
  }
  return lanes.map((lane) => lane.bars);
};

export const tickTimes = (period: Period) => {
  const times: number[] = [];
  for (let time = Math.ceil(period.from / (6 * hour)) * 6 * hour; time < period.to; time += 6 * hour) {
    times.push(time);
  }
  return times;
};
