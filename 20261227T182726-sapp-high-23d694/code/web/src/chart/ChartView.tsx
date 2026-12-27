import './chart.css';
import { useTranslation } from 'react-i18next';
import { BerthRowView } from './BerthRowView';
import type { ChartModel } from './chartModel';
import { ClosuresView } from './ClosuresView';
import { PassageView } from './PassageView';
import { chartRem } from './scale';
import { TideView } from './TideView';
import { TimeAxisView } from './TimeAxisView';

interface ChartViewProps {
  chart: ChartModel;
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function ChartView({ chart, chosenId, onChoose }: ChartViewProps) {
  const { t } = useTranslation();
  return (
    <section aria-label={t('board.chart')} tabIndex={0} className="overflow-x-auto border-4 border-double border-ink bg-paper-raised">
      <div className="chart-paper" style={{ minWidth: `${chartRem}rem` }}>
        {chart.ticks.map((tick) => (
          <div key={tick.at} className={`chart-tick ${tick.isMidnight ? 'chart-tick-midnight' : ''}`} style={{ left: `${tick.left}%` }} />
        ))}
        {chart.closures.map(({ closure, left, width }) => (
          <div key={closure.id} className="chart-closed" style={{ left: `${left}%`, width: `${width}%` }} />
        ))}
        <TimeAxisView hours={chart.hours} ticks={chart.ticks} />
        {chart.closures.length > 0 ? <ClosuresView closures={chart.closures} /> : null}
        <TideView tide={chart.tide} neededBottom={chart.passage?.neededBottom} />
        {chart.passage ? <PassageView passage={chart.passage} /> : null}
        <ul>
          {chart.rows.map((row) => (
            <BerthRowView key={row.berth.code} row={row} chosenId={chosenId} onChoose={onChoose} />
          ))}
        </ul>
        {chart.hasStays ? null : (
          <div className="border-t border-ink-soft">
            <p className="sticky left-0 w-fit max-w-72 px-2 py-3 sm:max-w-xl">{t('board.noStays')}</p>
          </div>
        )}
      </div>
    </section>
  );
}
