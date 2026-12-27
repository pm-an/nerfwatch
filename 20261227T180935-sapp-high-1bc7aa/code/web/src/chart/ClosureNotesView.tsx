import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import type { Chart } from './useChartBehavior';

/** Each closure has a line of its own, so that a long reason can wrap without touching another. */
export function ClosureNotesView({ chart }: { chart: Chart }) {
  const { t } = useTranslation();
  return (
    <div className="relative grid" style={{ width: chart.width }}>
      {chart.closures.map(({ closure, left, width }) => {
        const isLate = left > chart.width / 2;
        return (
          <div key={closure.id} className="flex py-1" style={isLate ? { paddingRight: chart.width - left - width, justifyContent: 'flex-end' } : { paddingLeft: left }}>
            <p className="max-w-96 border border-problem bg-problem-soft px-2 py-1 text-note wrap-anywhere">
              <span className="block font-semibold">{closure.reason}</span>
              <span className="block">{t('board.closure', { from: formatMoment(closure.from), to: formatMoment(closure.to) })}</span>
            </p>
          </div>
        );
      })}
    </div>
  );
}
