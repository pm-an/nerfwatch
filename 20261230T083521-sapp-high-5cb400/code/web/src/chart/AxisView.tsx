import { DAY, formatClock, formatDay } from '../shared/time';
import { marksIn, percent, position, TRACK_WIDTH } from './layout';

export function AxisView({ from }: { from: number }) {
  return (
    <div className="relative h-6 border-b border-ink-soft font-chart text-note">
      {marksIn(from)
        .filter((at) => position(at, from) < TRACK_WIDTH - 60)
        .map((at) => (
          <span key={at} className="absolute bottom-0 border-l border-ink-soft pl-1" style={{ left: percent(position(at, from)) }}>
            {at % DAY === 0 ? <strong>{formatDay(at)}</strong> : formatClock(at)}
          </span>
        ))}
    </div>
  );
}
