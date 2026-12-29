import { formatClock, formatDay, HOUR, PERIOD } from '../time';

const TICK = 6 * HOUR;
// A label that starts this close to the end would run off the plot.
const ROOM = 2 * HOUR;

export function AxisView({ from }: { from: number }) {
  const first = Math.ceil(from / TICK) * TICK;
  const ticks = Array.from({ length: PERIOD / TICK + 1 }, (_, index) => first + index * TICK).filter(
    (tick) => tick <= from + PERIOD - ROOM,
  );

  return (
    <div className="relative h-11 border-b border-ink">
      {ticks.map((tick, index) => (
        <span
          key={tick}
          className="absolute bottom-0 border-l border-ink-soft pl-1 text-note leading-5 text-ink-soft"
          style={{ left: `${((tick - from) / PERIOD) * 100}%` }}
        >
          {index === 0 || formatClock(tick) === '00:00' ? <span className="block font-bold text-ink">{formatDay(tick)}</span> : null}
          <span className="block">{formatClock(tick)}</span>
        </span>
      ))}
    </div>
  );
}
