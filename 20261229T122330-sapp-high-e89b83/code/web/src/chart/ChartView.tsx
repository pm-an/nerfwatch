import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../time/time';
import './chart.css';
import { BarView } from './BarView';
import { CHART_WIDTH, type Row } from './layout';
import { percent } from './percent';
import { LegendView } from './LegendView';
import { TideView } from './TideView';
import type { ChartBehavior } from './useChartBehavior';

interface ChartViewProps {
  behavior: ChartBehavior;
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function ChartView({ behavior, chosenId, onChoose }: ChartViewProps) {
  const { t } = useTranslation();
  const closuresId = useId();
  return (
    <section aria-label={t('board.chart')} className="grid min-w-0 gap-3 lg:sticky lg:top-4">
      <div className="grid grid-cols-[6.5rem_minmax(0,1fr)] border border-ink bg-paper-raised sm:grid-cols-[8rem_minmax(0,1fr)]">
        <BerthsView rows={behavior.rows} />
        <div role="group" aria-label={t('board.timeline')} tabIndex={0} className="chart-scroll overflow-x-auto border-l border-ink">
          <div className="relative" style={{ minWidth: `${CHART_WIDTH}rem` }}>
            <AxisView ticks={behavior.ticks} />
            <TideView tide={behavior.tide} nextHighWater={behavior.nextHighWater} passages={behavior.passages} />
            <div className="relative" style={behavior.tide.tones ? { backgroundImage: `linear-gradient(to right, ${behavior.tide.tones})` } : {}}>
              <MarksView behavior={behavior} />
              {behavior.rows.map((row) => (
                <RowView key={row.berth.code} row={row} chosenId={chosenId} onChoose={onChoose} />
              ))}
            </div>
          </div>
        </div>
      </div>
      <LegendView hasPassages={behavior.passages.length > 0} isNowInView={behavior.now !== undefined} />
      {behavior.closures.length > 0 ? (
        <div>
          <h2 id={closuresId} className="font-medium">
            {t('board.closures')}
          </h2>
          <ul aria-labelledby={closuresId} className="mt-1 grid gap-1 wrap-anywhere">
            {behavior.closures.map(({ id, from, to, reason }) => (
              <li key={id} className="border-l-4 border-problem pl-2">
                {t('board.closure', { from: formatMoment(from), to: formatMoment(to), reason })}
              </li>
            ))}
          </ul>
        </div>
      ) : null}
    </section>
  );
}

/** The berths stand beside the part that scrolls, so that they never cover a ship. */
function BerthsView({ rows }: { rows: Row[] }) {
  const { t } = useTranslation();
  return (
    <div>
      <div className="chart-axis" />
      <div className="chart-tide flex items-end px-2 pb-1 text-note text-ink-soft sm:px-3">{t('board.tide')}</div>
      <ul aria-label={t('board.berths')}>
        {rows.map(({ berth, height }) => (
          <li key={berth.code} className="border-t border-ink px-2 py-2 text-note text-ink-soft sm:px-3" style={{ height: `${height}rem` }}>
            <span className="font-chart text-lead leading-none text-ink">{berth.code}</span>
            <span className="block leading-tight">{t('board.berthSize', { length: berth.length })}</span>
            <span className="block leading-tight">{t('board.berthDepth', { depth: berth.depth })}</span>
            {berth.hasShorePower ? <span className="block leading-tight">{t('board.shorePower')}</span> : null}
          </li>
        ))}
      </ul>
    </div>
  );
}

function AxisView({ ticks }: { ticks: ChartBehavior['ticks'] }) {
  return (
    <div className="chart-axis relative text-note">
      {ticks.map(({ at, left, isDay, label }) => (
        <span key={at} className={`absolute inset-y-0 border-l pt-1.5 pl-1.5 ${isDay ? 'border-ink font-medium' : 'border-paper-edge text-ink-soft'}`} style={{ left: percent(left) }}>
          {label}
        </span>
      ))}
    </div>
  );
}

function MarksView({ behavior }: { behavior: ChartBehavior }) {
  return (
    <div aria-hidden="true" className="pointer-events-none absolute inset-0">
      {behavior.ticks.map(({ at, left, isDay }) => (
        <span key={at} className={`absolute inset-y-0 border-l ${isDay ? 'border-ink-soft' : 'chart-hour'}`} style={{ left: percent(left) }} />
      ))}
      {behavior.closures.map(({ id, left, width }) => (
        <span key={id} className="chart-closed absolute inset-y-0" style={{ left: percent(left), width: percent(width) }} />
      ))}
      {behavior.now === undefined ? null : <span className="absolute inset-y-0 border-l-2 border-focus" style={{ left: percent(behavior.now) }} />}
    </div>
  );
}

function RowView({ row, chosenId, onChoose }: { row: Row; chosenId: string | undefined; onChoose: (callId: string) => void }) {
  return (
    <div className="relative border-t border-ink pt-3" style={{ height: `${row.height}rem` }}>
      {row.lanes.map((lane, index) => (
        <div key={index} className="relative" style={{ height: `${lane.height}rem` }}>
          {lane.bars.map((placed) => (
            <BarView key={`${placed.bar.callId}${placed.bar.isPreview ? '-preview' : ''}`} placed={placed} isChosen={placed.bar.callId === chosenId} onChoose={onChoose} />
          ))}
        </div>
      ))}
    </div>
  );
}
