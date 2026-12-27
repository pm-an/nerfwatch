import { formatClock, formatDay, type Period } from '../time';
import { fraction, percent, tickTimes } from './layout';

export function AxisView({ period }: { period: Period }) {
  return (
    <div className="relative h-10 border-b border-ink-soft text-note">
      {tickTimes(period)
        // A tick close to the end has no room for its label.
        .filter((time) => fraction(time, period) <= 0.95)
        .map((time) => (
          <span key={time} className="absolute top-0 grid whitespace-nowrap pl-1" style={{ left: percent(fraction(time, period)) }}>
            <span className="font-medium">{formatClock(time)}</span>
            <span className="text-ink-soft">{formatDay(time)}</span>
          </span>
        ))}
    </div>
  );
}
