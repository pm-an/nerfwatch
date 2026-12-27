import { useId, type CSSProperties } from 'react';
import { useTranslation } from 'react-i18next';
import { formatClock, formatDay, formatMoment, formatSpanEnds } from '../time/time';
import { BerthRowView } from './BerthRowView';
import { LegendView } from './LegendView';
import { rowHeight } from './sizes';
import { TideView } from './TideView';
import type { ChartBehavior } from './useChartBehavior';

const heightFormat = new Intl.NumberFormat('en-US', { minimumFractionDigits: 1, maximumFractionDigits: 3 });

type ChartViewProps = ChartBehavior & { onChoose: (callId: string) => void };

function BerthNamesView({ rows }: Pick<ChartBehavior, 'rows'>) {
  const { t } = useTranslation();
  return (
    <ul className="w-28 shrink-0 border-r border-ink pt-(--chart-head)">
      {rows.map(({ berth, lanes }) => (
        <li key={berth.code} className="border-t border-ink px-2 py-1 text-note" style={{ height: rowHeight(lanes) }}>
          <span className="block font-chart text-lead leading-tight">{berth.code}</span>
          <span className="block leading-tight">{t('board.berthLength', { length: berth.length })}</span>
          <span className="block leading-tight">{t('board.berthDepth', { depth: berth.depth })}</span>
          {berth.hasShorePower ? <span className="block leading-tight">{t('board.power')}</span> : null}
        </li>
      ))}
    </ul>
  );
}

function AxisView({ ticks, width }: Pick<ChartBehavior, 'ticks' | 'width'>) {
  return (
    <div className="axis relative" style={{ '--hour': `${width / 48}px` } as CSSProperties}>
      {ticks.map(({ time, left, hasText }) => (
        <span key={time} className="absolute bottom-3 border-l border-ink pl-1 text-note" style={{ left }}>
          {hasText ? (new Date(time).getUTCHours() === 0 ? <strong>{formatDay(time)}</strong> : formatClock(time)) : null}
        </span>
      ))}
    </div>
  );
}

function ClosureTextsView({ closures }: Pick<ChartBehavior, 'closures'>) {
  const { t } = useTranslation();
  const id = useId();
  if (closures.length === 0) {
    return null;
  }
  return (
    <div className="border-l-4 border-problem pl-3">
      <h3 id={id} className="font-semibold">{t('board.closures')}</h3>
      <ul aria-labelledby={id}>
        {closures.map(({ id: key, from, to, reason }) => (
          <li key={key} className="wrap-anywhere">{t('board.closure', { ...formatSpanEnds(from, to), reason })}</li>
        ))}
      </ul>
    </div>
  );
}

export function ChartView({ onChoose, ...chart }: ChartViewProps) {
  const { t } = useTranslation();
  const id = useId();
  const { setScroller, width, ticks, rows, closures, shallow, samples, highWater, chosenId } = chart;
  const isTideKnown = samples.some(({ height }) => height !== null);
  const tideText = highWater
    ? t('board.tideSummary', { height: heightFormat.format(highWater.height), time: formatMoment(highWater.time) })
    : t('board.tideUnknown');
  return (
    <section aria-labelledby={id} className="grid grid-cols-1 gap-3">
      <div className="flex flex-wrap items-baseline justify-between gap-x-6">
        <h2 id={id} className="font-chart text-lead">{t('board.chart')}</h2>
        <p>{tideText}</p>
      </div>
      <div className="flex border border-ink bg-paper-raised">
        <BerthNamesView rows={rows} />
        <div ref={setScroller} role="group" aria-label={t('board.timeline')} tabIndex={0} className="min-w-0 grow overflow-x-auto">
          <div className="relative" style={{ width }}>
            <AxisView ticks={ticks} width={width} />
            <TideView samples={samples} width={width} summary={tideText} isKnown={isTideKnown} />
            <div className="relative">
              {rows.map(({ berth, stays, lanes }) => (
                <BerthRowView key={berth.code} berth={berth} stays={stays} lanes={lanes} samples={samples} shallow={shallow} closures={closures} chosenId={chosenId} onChoose={onChoose} />
              ))}
            </div>
          </div>
        </div>
      </div>
      <ClosureTextsView closures={closures} />
      <LegendView hasClosures={closures.length > 0} hasShallow={shallow.length > 0} />
    </section>
  );
}
