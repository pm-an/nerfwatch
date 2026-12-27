import type { Closure } from '../api/client';
import type { Period } from '../time';
import { fraction, percent, span, tickTimes } from './layout';

interface BackdropProps {
  period: Period;
  closures: readonly Closure[];
  windows: readonly Period[];
}

/** Behind the berths: the hours, the closures and the water that lets the chosen ship pass. */
export function BackdropView({ period, closures, windows }: BackdropProps) {
  return (
    <div aria-hidden className="pointer-events-none absolute inset-0">
      {windows.map((window) => (
        <span key={window.from} className="passing absolute inset-y-0" style={span(window.from, window.to, period)} />
      ))}
      {closures.map((closure) => (
        <span key={closure.id} className="closed absolute inset-y-0" style={span(Date.parse(closure.from), Date.parse(closure.to), period)} />
      ))}
      {tickTimes(period).map((time) => (
        <span key={time} className="absolute inset-y-0 border-l border-paper-edge" style={{ left: percent(fraction(time, period)) }} />
      ))}
    </div>
  );
}
