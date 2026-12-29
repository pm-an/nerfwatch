import type { RefCallback } from 'react';
import { useTranslation } from 'react-i18next';
import { formatTime } from '../time/time';
import { BerthView } from './BerthView';
import type { ChartModel } from './useChartBehavior';
import { TideView } from './TideView';

interface ChartViewProps {
  chart: ChartModel;
  chartRef: RefCallback<HTMLDivElement>;
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function ChartView({ chart, chartRef, chosenId, onChoose }: ChartViewProps) {
  const { t } = useTranslation();
  const isEmpty = chart.berths.every((row) => row.lanes.length === 0);
  return (
    <section aria-label={t('board.chart')} className="grid min-w-0 gap-3">
      <div role="group" aria-label={t('board.timeline')} tabIndex={0} className="overflow-x-auto border border-ink-soft bg-paper-raised">
        <div ref={chartRef} className="chart-paper relative isolate text-note">
          <BackdropView chart={chart} />
          <div className="relative h-6 border-b border-ink-soft bg-paper-raised">
            {chart.ticks.map((tick) => (
              <span key={tick.key} className={`absolute top-0.5 whitespace-nowrap ${tick.isMidnight ? 'font-semibold' : ''}`} style={{ left: tick.left }}>
                {tick.text}
              </span>
            ))}
          </div>
          <TideView chart={chart} />
          {chart.berths.map(({ berth, lanes }) => (
            <BerthView key={berth.code} berth={berth} lanes={lanes} chosenId={chosenId} onChoose={onChoose} />
          ))}
        </div>
      </div>
      {isEmpty ? <p className="text-ink-soft">{t('board.noStays')}</p> : null}
      {chart.closures.length > 0 ? (
        <ul className="grid gap-1">
          {chart.closures.map((closure) => (
            <li key={closure.id} className="chart-closed px-3 py-1 wrap-anywhere">
              <span className="font-medium">{t('board.closed', { from: formatTime(closure.from), to: formatTime(closure.to) })}</span>{' '}
              <span>{closure.reason}</span>
            </li>
          ))}
        </ul>
      ) : null}
    </section>
  );
}

/** What lies behind the ships: the water by tone, closures, and when the water lets the chosen ship pass. */
function BackdropView({ chart }: { chart: ChartModel }) {
  const width = chart.curve.at(-1)?.x ?? 0;
  const tones = chart.curve.map(
    ({ x, share }) => `color-mix(in srgb, var(--color-water) ${Math.round(share * 100)}%, var(--color-paper-raised)) ${x}px`,
  );
  return (
    <div aria-hidden="true" className="absolute inset-0 -z-10">
      <div className="absolute inset-y-0 left-0" style={{ width, backgroundImage: `linear-gradient(to right, ${tones.join(', ')})` }} />
      {chart.windows.map((window) => (
        <div key={window.key} className="chart-passable absolute inset-y-0" style={{ left: window.left, width: window.width }} />
      ))}
      {chart.closures.map((closure) => (
        <div key={closure.id} className="chart-closed absolute inset-y-0" style={closure.span} />
      ))}
    </div>
  );
}
