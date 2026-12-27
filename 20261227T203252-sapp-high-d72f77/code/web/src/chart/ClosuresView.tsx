import { useTranslation } from 'react-i18next';
import type { Closure } from '../api/client';
import { formatMoment, type Period } from '../time';
import { fraction, inside, percent } from './layout';

const reasonStyle = (closure: Closure, period: Period) => {
  const left = inside(fraction(Date.parse(closure.from), period));
  const right = inside(fraction(Date.parse(closure.to), period));
  // The reason grows towards the wider side of the chart, and wraps before it reaches the edge.
  return left < 0.5
    ? { marginLeft: percent(left), maxWidth: percent(1 - left) }
    : { marginLeft: 'auto', marginRight: percent(1 - right), maxWidth: percent(right) };
};

export function ClosuresView({ period, closures }: { period: Period; closures: readonly Closure[] }) {
  const { t } = useTranslation();
  return (
    <ul className="relative">
      {closures.map((closure) => (
        <li key={closure.id} className="border-b border-paper-edge py-1 text-note text-problem">
          <p className="w-max font-medium [overflow-wrap:anywhere]" style={reasonStyle(closure, period)}>
            {closure.reason}
            <span className="sr-only">{t('board.closed', { from: formatMoment(closure.from), to: formatMoment(closure.to) })}</span>
          </p>
        </li>
      ))}
    </ul>
  );
}
