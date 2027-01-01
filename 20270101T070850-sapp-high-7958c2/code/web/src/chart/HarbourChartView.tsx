import './chart.css';
import { Fragment, type RefObject } from 'react';
import { useTranslation } from 'react-i18next';
import { Notice } from '../shared/Notice';
import { formatClock, formatDay } from '../shared/time';
import { ChartLabel } from './ChartLabel';
import type { ChartModel } from './chartModel';
import { axisTimes, CHART_WIDTH, percent, toBox, toPosition } from './lanes';
import { StayView } from './StayView';
import { TideView } from './TideView';

interface HarbourChartViewProps {
  /** Null while the harbour is loading. */
  chart: ChartModel | null;
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
  regionRef: RefObject<HTMLElement | null>;
}

const MIDNIGHT = '00:00';
const AXIS_HEIGHT = 'h-10';
const TIDE_HEIGHT = 'h-28';
const rowClass = 'border-t border-ink-soft';

const tone = (depth: number | null) =>
  depth === null ? 'var(--color-paper)' : `color-mix(in srgb, var(--color-water) ${Math.round(depth * 100)}%, var(--color-water-shallow))`;

export function HarbourChartView({ chart, selectedId, onChoose, regionRef }: HarbourChartViewProps) {
  const { t } = useTranslation();
  if (!chart) {
    return (
      <section ref={regionRef} tabIndex={-1} aria-label={t('board.chart')} className="min-h-96">
        <Notice tone="progress">{t('board.loading')}</Notice>
      </section>
    );
  }

  const { period, tide, closures, rows } = chart;
  const marks = axisTimes(period).map((time) => ({ time, left: percent(toBox({ from: time, to: period.to }, period)?.left ?? 0) }));
  const hasClosures = closures.placed.length > 0;
  const bands = closures.bands.map(({ id, box }) => (
    <div key={id} className="chart-closure absolute inset-y-0" style={{ left: percent(box.left), width: percent(box.width) }} />
  ));
  return (
    <section ref={regionRef} tabIndex={-1} aria-label={t('board.chart')} className="flex border border-ink bg-paper-raised">
      <div className="w-25 shrink-0 border-r border-ink">
        <div className={AXIS_HEIGHT} />
        <div className={`${rowClass} ${TIDE_HEIGHT} px-2 pt-1`}>{t('board.tideLabel')}</div>
        {hasClosures ? (
          <div className={`${rowClass} px-2 pt-1 text-problem`} style={{ height: `${closures.height}rem` }}>
            {t('board.closed')}
          </div>
        ) : null}
        {rows.map(({ berth, height }) => (
          <div key={berth.code} className={`${rowClass} px-2 text-note`} style={{ height: `${height}rem` }}>
            <p className="font-chart text-title leading-tight">{berth.code}</p>
            <p>{t('board.berthLength', { value: berth.length })}</p>
            <p>{t('board.berthDepth', { value: berth.depth })}</p>
            {berth.hasShorePower ? <p>{t('board.shorePower')}</p> : null}
          </div>
        ))}
      </div>
      <div tabIndex={0} role="group" aria-label={t('board.timeline')} className="min-w-0 grow overflow-x-auto overflow-y-hidden">
        <div style={{ minWidth: `${CHART_WIDTH}rem` }}>
          <div className={`relative ${AXIS_HEIGHT} text-note`}>
            {marks.map(({ time, left }) => (
              <span key={time} className="absolute inset-y-0 flex flex-col justify-end border-l border-ink-soft pl-1 leading-tight" style={{ left }}>
                {formatClock(time) === MIDNIGHT ? <span className="font-medium">{formatDay(time)}</span> : null}
                <span>{formatClock(time)}</span>
              </span>
            ))}
          </div>
          <div className={`${rowClass} ${TIDE_HEIGHT}`}>
            <TideView tide={tide} />
          </div>
          {hasClosures ? (
            <div className={`${rowClass} relative`} style={{ height: `${closures.height}rem` }}>
              {closures.placed.map((placed) => (
                <Fragment key={placed.item.closure.id}>
                  {placed.shape.body ? <div className="chart-closure absolute" style={toPosition(placed.shape.body, placed.lane)} /> : null}
                  <ChartLabel placed={placed} className="text-problem" />
                </Fragment>
              ))}
            </div>
          ) : null}
          {rows.map(({ berth, height, depths, stays }) => (
            <div
              key={berth.code}
              className={`${rowClass} relative`}
              style={{ height: `${height}rem`, backgroundImage: `linear-gradient(to right, ${depths.map(tone).join(', ')})` }}
            >
              {bands}
              {stays.map((placed) => (
                <StayView
                  key={`${placed.item.stay.callId}-${placed.item.stay.isProposed ? 'proposed' : 'planned'}`}
                  placed={placed}
                  isSelected={placed.item.stay.callId === selectedId}
                  onChoose={onChoose}
                />
              ))}
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}
