import { useTranslation } from 'react-i18next';
import { formatMoment } from '../time/time';
import type { ChartModel } from './chartModel';

interface ClosuresViewProps {
  closures: ChartModel['closures'];
}

/** Every closure has a line of its own, so that a long reason never runs into another one. */
export function ClosuresView({ closures }: ClosuresViewProps) {
  const { t } = useTranslation();
  return (
    <ul className="grid gap-1 py-2">
      {closures.map(({ closure, left, width }) => (
        <li key={closure.id}>
          <div className="h-1.5 min-w-1 bg-problem" style={{ marginLeft: `${left}%`, width: `${width}%` }} aria-hidden="true" />
          <div
            className="w-72 bg-paper-raised px-1 text-note wrap-anywhere"
            style={{ marginLeft: `clamp(0rem, ${left}cqw, 100cqw - 18rem)` }}
          >
            <p className="font-bold text-problem">{closure.reason}</p>
            <p>{t('board.closure', { from: formatMoment(Date.parse(closure.from)), to: formatMoment(Date.parse(closure.to)) })}</p>
          </div>
        </li>
      ))}
    </ul>
  );
}
