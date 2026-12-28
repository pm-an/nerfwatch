import { useId, type RefObject } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import type { AxisLabel, Chart, Tone } from './buildChart';
import './chart.css';
import { chartWidth } from './layout';
import { ShipView } from './ShipView';
import { TideView } from './TideView';

interface ChartViewProps {
  chart: Chart;
  chosenId: string | undefined;
  chartRef: RefObject<HTMLElement | null>;
  onChoose: (callId: string) => void;
}

export function ChartView({ chart, chosenId, chartRef, onChoose }: ChartViewProps) {
  const { t } = useTranslation();
  const summaryId = useId();
  const { nextHigh } = chart.tide;
  return (
    <section
      ref={chartRef}
      tabIndex={-1}
      aria-label={t('board.chart')}
      className="min-w-0 border-4 border-double border-ink bg-paper-raised lg:sticky lg:top-6"
    >
      <p id={summaryId} className="border-b border-ink px-3 py-1 font-chart text-water-deep italic">
        {nextHigh
          ? t('board.tideSummary', { height: nextHigh.height.toFixed(1), time: formatMoment(nextHigh.at) })
          : t('board.tideUnknown')}
      </p>
      <div className="grid grid-cols-[6.5rem_minmax(0,1fr)]">
        <BerthNamesView chart={chart} />
        <div tabIndex={0} role="group" aria-label={t('board.timeline')} className="overflow-x-auto overflow-y-hidden -outline-offset-2">
          <div className="time-axis relative" style={{ minWidth: `${chartWidth}rem` }}>
            <div className="scale-bar h-2 border-b border-ink" />
            <LabelsView labels={chart.ticks} />
            <TideView tide={chart.tide} open={chart.open} describedBy={summaryId} />
            <LabelsView labels={chart.tide.labels} />
            <div className="relative">
              {chart.rows.map((row) => (
                <div
                  key={row.berth.code}
                  className="border-t border-ink-soft"
                  style={{ height: `${row.height}rem`, background: toGradient(row.tones) }}
                />
              ))}
              <ClosedWaterView chart={chart} />
              <ShipsView chart={chart} chosenId={chosenId} onChoose={onChoose} />
            </div>
          </div>
        </div>
      </div>
      <ClosuresView chart={chart} />
    </section>
  );
}

function BerthNamesView({ chart }: { chart: Chart }) {
  const { t } = useTranslation();
  return (
    <div className="border-r border-ink">
      <div className="h-2 border-b border-ink" />
      <div className="h-11" />
      <div className="flex h-28 items-end border-t border-paper-edge px-2 pb-2 font-chart italic text-water-deep">{t('board.tide')}</div>
      <div className="h-11" />
      <ul>
        {chart.rows.map(({ berth, height }) => (
          <li key={berth.code} className="border-t border-ink-soft px-2 pt-1.5 text-note leading-5" style={{ height: `${height}rem` }}>
            <p className="font-chart text-lead leading-6">{t('board.berth', { code: berth.code })}</p>
            <p>{t('board.berthLength', { value: berth.length })}</p>
            <p>{t('board.berthDepth', { value: berth.depth })}</p>
            {berth.hasShorePower ? <p>{t('board.berthPower')}</p> : null}
          </li>
        ))}
      </ul>
    </div>
  );
}

function LabelsView({ labels }: { labels: readonly AxisLabel[] }) {
  return (
    <div className="relative h-11 text-note leading-5">
      {labels.map((label) => (
        <span key={label.key} className="absolute top-0 grid h-11 border-l border-ink-soft pl-1" style={{ left: `${label.left}cqw` }}>
          <span>{label.upper}</span>
          <span>{label.lower}</span>
        </span>
      ))}
    </div>
  );
}

function ClosedWaterView({ chart }: { chart: Chart }) {
  return chart.closures.map((closure) => (
    <span
      key={closure.id}
      aria-hidden="true"
      className="closed-water absolute inset-y-0 border-x border-problem"
      style={{ left: `${closure.left}cqw`, width: `${closure.width}cqw` }}
    />
  ));
}

function ShipsView({ chart, chosenId, onChoose }: Omit<ChartViewProps, 'chartRef'>) {
  return (
    <div className="absolute inset-x-0 top-0">
      {chart.rows.map((row) => (
        <div key={row.berth.code} className="relative" style={{ height: `${row.height}rem` }}>
          {row.bars.map((bar) => (
            <ShipView
              key={`${bar.callId}-${bar.isPlanned ? 'planned' : 'preview'}`}
              bar={bar}
              isChosen={bar.isPlanned && bar.callId === chosenId}
              onChoose={onChoose}
            />
          ))}
        </div>
      ))}
    </div>
  );
}

function ClosuresView({ chart }: { chart: Chart }) {
  const { t } = useTranslation();
  if (chart.closures.length === 0) {
    return null;
  }
  return (
    <div className="border-t border-ink px-3 py-2 text-note">
      <h2 className="flex items-center gap-2 font-chart text-body text-problem">
        <span aria-hidden="true" className="closed-water inline-block h-4 w-6 border border-problem" />
        {t('board.closures')}
      </h2>
      <ul>
        {chart.closures.map((closure) => (
          <li key={closure.id} className="wrap-anywhere">
            <span className="text-ink-soft">
              {t('calls.range', { from: formatMoment(closure.from), to: formatMoment(closure.to) })}
            </span>{' '}
            <span>{closure.reason}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}

function toGradient(tones: readonly Tone[]) {
  const stops = tones.map(({ at, depth }) =>
    depth === null
      ? `var(--color-paper-raised) ${at}%`
      : `color-mix(in srgb, var(--color-water) ${Math.round(depth * 100)}%, var(--color-water-shallow)) ${at}%`,
  );
  return `linear-gradient(to right, ${stops.join(', ')})`;
}
