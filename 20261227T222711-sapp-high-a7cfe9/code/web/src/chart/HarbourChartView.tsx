import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { BarView } from './BarView';
import type { ChartModel, ClosureMark } from './chartModel';
import { CHART_WIDTH } from './layout';
import { inFlow, overlay } from './position';
import { TideView } from './TideView';

interface HarbourChartViewProps {
  chart: ChartModel;
  tideSummary: string;
  ship: string | undefined;
  selectedId: string | undefined;
  onSelect: (callId: string) => void;
}

function AxisView({ ticks }: { ticks: ChartModel['ticks'] }) {
  return (
    <div className="relative h-11 text-note text-ink-soft">
      {ticks.map((tick) => (
        <span key={tick.left} className="absolute top-0 h-full border-l border-ink-soft pl-1" style={{ left: `${String(tick.left)}%` }}>
          {/* A label too close to the end would stick out of the chart. */}
          {tick.left > 93 ? null : (
            <>
              <span className="block">{tick.time}</span>
              <span className="block font-chart font-semibold whitespace-nowrap text-ink">{tick.date}</span>
            </>
          )}
        </span>
      ))}
    </div>
  );
}

function ClosureView({ closure }: { closure: ClosureMark }) {
  const atEnd = closure.anchor === 'end';
  const margin = atEnd ? { marginRight: `${String(100 - closure.span.right)}%` } : { marginLeft: `${String(closure.span.left)}%` };
  return (
    <li className="py-0.5">
      <span aria-hidden="true" className="block h-2 min-w-1 bg-problem" style={inFlow(closure.span)} />
      <span className={`block w-fit max-w-1/2 text-note font-medium break-words text-problem ${atEnd ? 'ml-auto text-right' : ''}`} style={margin}>
        {closure.reason}
      </span>
    </li>
  );
}

function BerthsView({ chart, selectedId, onSelect }: Pick<HarbourChartViewProps, 'chart' | 'selectedId' | 'onSelect'>) {
  const { t } = useTranslation();
  return (
    <div className="relative" style={{ backgroundImage: chart.water }}>
      {chart.windows.map((span) => (
        <span key={span.left} aria-hidden="true" className="absolute inset-y-0 border-x border-dashed border-water-deep bg-water/25" style={overlay(span)} />
      ))}
      {chart.closures.map((closure) => (
        <span key={closure.id} aria-hidden="true" className="absolute inset-y-0 bg-problem-soft" style={overlay(closure.span)} />
      ))}
      {chart.rows.map(({ berth, lanes }) => (
        <div key={berth.code} className="relative min-h-20 border-b border-paper-edge pb-2">
          <h2 className="sticky left-0 flex w-fit max-w-80 flex-wrap items-baseline gap-x-2 rounded-chart bg-paper-raised px-1 pt-1">
            <span className="font-chart text-lead font-semibold">{t('board.berth', { berth: berth.code })}</span>
            <span className="text-note text-ink-soft">{t('board.berthFacts', { length: berth.length, depth: berth.depth })}</span>
            {berth.hasShorePower ? <span className="text-note text-ink-soft">{t('board.shorePower')}</span> : null}
          </h2>
          {lanes.map((lane) => (
            <div key={lane[0]?.key} className="grid grid-cols-[minmax(0,1fr)]">
              {lane.map((bar) => (
                <BarView key={bar.key} bar={bar} selected={bar.callId === selectedId} onSelect={onSelect} />
              ))}
            </div>
          ))}
        </div>
      ))}
    </div>
  );
}

function KeyView({ ship }: { ship: string | undefined }) {
  const { t } = useTranslation();
  const entries = [
    { mark: 'bg-ship', text: t('board.keyStay') },
    { mark: 'border border-ship bg-paper-raised', text: t('board.keyTransit') },
    { mark: 'border-2 border-dashed border-ship-preview', text: t('board.keyProposed') },
    { mark: 'bg-problem', text: t('board.keyClosure') },
    ...(ship === undefined ? [] : [{ mark: 'border-x-2 border-water-deep bg-water-shallow', text: t('board.keyWindow', { vessel: ship }) }]),
  ];
  return (
    <ul className="flex flex-wrap gap-x-4 gap-y-1 text-note text-ink-soft">
      {entries.map((entry) => (
        <li key={entry.text} className="flex min-w-0 items-center gap-2">
          <span aria-hidden="true" className={`h-3 w-5 shrink-0 ${entry.mark}`} />
          <span className="min-w-0 break-all">{entry.text}</span>
        </li>
      ))}
    </ul>
  );
}

export function HarbourChartView({ chart, tideSummary, ship, selectedId, onSelect }: HarbourChartViewProps) {
  const { t } = useTranslation();
  const summaryId = useId();
  return (
    <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] content-start gap-2">
      <p id={summaryId} className="font-chart text-lead text-water-deep">
        {tideSummary}
      </p>
      <section aria-label={t('board.chart')} tabIndex={0} className="overflow-x-auto border border-ink bg-paper-raised">
        <div style={{ minWidth: `${String(CHART_WIDTH)}px` }}>
          <AxisView ticks={chart.ticks} />
          <TideView tide={chart.tide} windows={chart.windows} summaryId={summaryId} />
          {chart.closures.length === 0 ? null : (
            <ul aria-label={t('board.closures')} className="py-1">
              {chart.closures.map((closure) => (
                <ClosureView key={closure.id} closure={closure} />
              ))}
            </ul>
          )}
          <BerthsView chart={chart} selectedId={selectedId} onSelect={onSelect} />
        </div>
      </section>
      <KeyView ship={ship} />
    </div>
  );
}
