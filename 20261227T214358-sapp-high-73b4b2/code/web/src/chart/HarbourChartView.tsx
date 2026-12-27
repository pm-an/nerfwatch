import './chart.css';
import { useTranslation } from 'react-i18next';
import { formatClock, formatDay, formatShort } from '../shared/time';
import { BerthRowView } from './BerthRowView';
import type { ChartModel } from './chartModel';
import { PLOT_WIDTH } from './lanes';
import { TideView } from './TideView';

const EDGE = 8;

interface HarbourChartViewProps {
  model: ChartModel;
  selectedId: string | undefined;
  /** The ship whose passing windows are shaded. */
  windowsFor: string | undefined;
  onSelect: (callId: string) => void;
}

function BackdropView({ model }: { model: ChartModel }) {
  return (
    <div aria-hidden className="pointer-events-none absolute inset-0 -z-10">
      {model.windows.map((window) => (
        <div
          key={window.key}
          className="absolute inset-y-0 border-x border-ship-preview/60 bg-ship-preview/10"
          style={{ left: `${String(window.left)}%`, width: `${String(window.width)}%` }}
        />
      ))}
      {model.ticks.map((tick) => (
        <div key={tick.at} className="absolute inset-y-0 border-l border-ink-soft/20" style={{ left: `${String(tick.left)}%` }} />
      ))}
      {model.closures.map((closure) => (
        <div
          key={closure.key}
          className="hatch-closure absolute inset-y-0 border-x-2 border-problem"
          style={{ left: `${String(closure.left)}%`, width: `${String(closure.width)}%` }}
        />
      ))}
    </div>
  );
}

function TimeAxisView({ ticks }: { ticks: ChartModel['ticks'] }) {
  return (
    <div className="relative h-11 text-note">
      {ticks.map((tick, index) => (
        <span key={tick.at} className="absolute top-0 pl-1 leading-5" style={{ left: `${String(tick.left)}%` }}>
          <span className="block">{formatClock(tick.at)}</span>
          {index === 0 || formatClock(tick.at) === '00:00' ? <span className="block font-bold">{formatDay(tick.at)}</span> : null}
        </span>
      ))}
    </div>
  );
}

export function HarbourChartView({ model, selectedId, windowsFor, onSelect }: HarbourChartViewProps) {
  const { t } = useTranslation();
  return (
    <section aria-label={t('board.chart')} className="min-w-0 rounded-chart border border-ink-soft bg-paper-raised">
      <div role="group" aria-label={t('chart.timeline')} tabIndex={0} className="overflow-x-auto">
        <div style={{ minWidth: PLOT_WIDTH + 2 * EDGE, paddingInline: EDGE }}>
          <div className="relative isolate">
            <BackdropView model={model} />
            <TimeAxisView ticks={model.ticks} />
            <TideView path={model.tidePath} highWater={model.highWater} />
            {model.rows.map((row) => (
              <BerthRowView key={row.berth.code} row={row} selectedId={selectedId} onSelect={onSelect} />
            ))}
          </div>
        </div>
      </div>
      <div className="grid gap-1 border-t border-paper-edge px-3 py-2 text-note wrap-anywhere">
        {model.rows.every((row) => row.lanes.length === 0) ? <p className="text-ink-soft">{t('chart.empty')}</p> : null}
        {windowsFor === undefined ? null : <p className="text-ship-preview">{t('chart.windows', { vessel: windowsFor })}</p>}
        {model.closures.length === 0 ? null : (
          <ul className="grid gap-1">
            {model.closures.map((closure) => (
              <li key={closure.key} className="border-l-4 border-problem bg-problem-soft px-2 py-1">
                {t('chart.closure', { from: formatShort(Date.parse(closure.from)), to: formatShort(Date.parse(closure.to)) })}{' '}
                <span className="font-medium">{closure.reason}</span>
              </li>
            ))}
          </ul>
        )}
      </div>
    </section>
  );
}
