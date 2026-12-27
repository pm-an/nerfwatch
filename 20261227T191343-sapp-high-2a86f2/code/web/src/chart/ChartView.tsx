import './chart.css';
import { useTranslation } from 'react-i18next';
import { formatClock, formatDate, formatTime } from '../shared/time';
import { BarView } from './BarView';
import { chartId } from './chartId';
import { LegendView } from './LegendView';
import { TideView } from './TideView';
import type { BerthRow, ChartViewProps } from './useChartBehavior';

const laneHeight = 36;
const rowPadding = 12;
const lowestRow = 104;

const rowHeight = ({ laneCount }: BerthRow) => Math.max(laneCount * laneHeight + 2 * rowPadding, lowestRow);

function BerthHeadingView({ row }: { row: BerthRow }) {
  const { t } = useTranslation();
  const { berth } = row;
  return (
    <div className="border-t border-paper-edge py-2 pr-2 text-note text-ink-soft" style={{ height: rowHeight(row) }}>
      <h3 className="font-chart text-lead text-ink">{t('board.berth', { berth: berth.code })}</h3>
      <p>{t('board.berthSize', { length: berth.length })}</p>
      <p>{t('board.berthDepth', { depth: berth.depth })}</p>
      {berth.hasShorePower ? <p>{t('board.shorePower')}</p> : null}
    </div>
  );
}

function AxisView({ ticks }: Pick<ChartViewProps, 'ticks'>) {
  return (
    <div className="relative h-11 text-note">
      {ticks.map(({ at, left }) => (
        <div key={at} className="absolute top-0 h-full border-l border-ink-soft pl-1.5 leading-5" style={{ left }}>
          <p className="font-medium">{formatClock(at)}</p>
          {formatClock(at) === '00:00' ? <p className="text-ink-soft">{formatDate(at)}</p> : null}
        </div>
      ))}
    </div>
  );
}

function ClosureListView({ closures }: Pick<ChartViewProps, 'closures'>) {
  const { t } = useTranslation();
  return closures.length > 0 ? (
    <ul aria-label={t('board.closures')} className="grid gap-1 text-note">
      {closures.map(({ closure }) => (
        <li key={closure.id} className="flex gap-2">
          <span className="closed-water mt-0.5 h-4 w-6 shrink-0 border-x border-problem" />
          <span className="min-w-0 wrap-anywhere">
            <span className="text-ink-soft">
              {t('board.closure', { from: formatTime(Date.parse(closure.from)), to: formatTime(Date.parse(closure.to)) })}
            </span>{' '}
            <strong className="font-medium">{closure.reason}</strong>
          </span>
        </li>
      ))}
    </ul>
  ) : null;
}

export function ChartView(chart: ChartViewProps) {
  const { t } = useTranslation();
  const { scroller, width, ticks, drawing, rows, passable, closures, chosenId, choose } = chart;
  return (
    <section aria-label={t('board.chart')} className="grid min-w-0 gap-3 rounded-chart border border-ink-soft bg-paper-raised p-3 sm:p-4">
      <div className="grid grid-cols-[5.75rem_minmax(0,1fr)]">
        <div>
          <h2 className="flex h-49 items-end pb-3 font-chart text-lead">{t('board.tideLabel')}</h2>
          {rows.map((row) => (
            <BerthHeadingView key={row.berth.code} row={row} />
          ))}
        </div>
        <div
          ref={scroller}
          id={chartId}
          role="group"
          aria-label={t('board.timeline')}
          tabIndex={0}
          className="overflow-x-auto overflow-y-hidden motion-safe:scroll-smooth"
        >
          <div className="relative" style={{ width }}>
            <AxisView ticks={ticks} />
            <TideView drawing={drawing} width={width} passable={passable} />
            <div style={{ backgroundImage: drawing.tone }}>
              {rows.map((row) => (
                <div key={row.berth.code} className="relative border-t border-ink-soft" style={{ height: rowHeight(row) }}>
                  {ticks.map(({ at, left }) => (
                    <span key={at} className="absolute inset-y-0 border-l border-paper-edge" style={{ left }} />
                  ))}
                  {closures.map(({ closure, left, width: closedWidth }) => (
                    <span key={closure.id} className="closed-water absolute inset-y-0 border-x border-problem" style={{ left, width: closedWidth }} />
                  ))}
                  {row.bars.map((bar) => (
                    <BarView
                      key={bar.stay.key}
                      bar={bar}
                      top={rowPadding + bar.lane * laneHeight}
                      isChosen={!bar.stay.isProposed && bar.stay.callId === chosenId}
                      choose={choose}
                    />
                  ))}
                </div>
              ))}
            </div>
          </div>
        </div>
      </div>
      <ClosureListView closures={closures} />
      <LegendView isShipChosen={chosenId !== undefined} />
    </section>
  );
}
