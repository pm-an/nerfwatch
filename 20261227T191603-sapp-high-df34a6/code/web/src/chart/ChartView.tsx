import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { momentText } from '../shared/time';
import { BarView } from './BarView';
import { ROW_HEIGHT, TIDE_HEIGHT, type ClosureMark, type Lane, type Span, type Tick } from './layout';
import { TideView } from './TideView';
import type { ChartBehavior } from './useChartBehavior';
import './chart.css';

function box({ left, width }: Span) {
  return { left, width };
}

/** A line of text that stays in sight while the chart scrolls sideways. */
function Caption({ frameWidth, children }: { frameWidth: number; children: ReactNode }) {
  return (
    <div className="sticky left-0 flex w-fit flex-wrap items-baseline gap-x-3 px-2 py-1" style={{ maxWidth: frameWidth }}>
      {children}
    </div>
  );
}

function Axis({ ticks }: { ticks: readonly Tick[] }) {
  return (
    <div aria-hidden="true" className="relative h-7 border-b border-ink">
      {ticks.map((tick) => (
        <div key={tick.at} className="absolute inset-y-0 border-l border-ink pl-1" style={{ left: tick.x }}>
          {tick.hasRoom ? (
            <span className={`text-note whitespace-nowrap ${tick.isDay ? 'font-semibold' : 'text-ink-soft'}`}>{tick.text}</span>
          ) : null}
        </div>
      ))}
    </div>
  );
}

type BackdropProps = Pick<ChartBehavior, 'ticks' | 'closures' | 'veils'>;

function Backdrop({ ticks, closures, veils }: BackdropProps) {
  return (
    <>
      {veils.map((veil) => (
        <div key={veil.left} className="chart-veil absolute inset-y-0" style={box(veil)} />
      ))}
      {closures.map(({ closure, band }) => (
        <div key={closure.id} className="absolute inset-y-0 border-x border-problem bg-problem-soft" style={box(band)} />
      ))}
      {ticks.map((tick) => (
        <div key={tick.at} className="chart-gridline absolute inset-y-0" style={{ left: tick.x }} />
      ))}
    </>
  );
}

function ClosureMarks({ closures }: { closures: readonly ClosureMark[] }) {
  const rows = Math.max(...closures.map((mark) => mark.row + 1));
  return (
    <div aria-hidden="true" className="relative" style={{ height: rows * ROW_HEIGHT }}>
      {closures.map((mark) => (
        <div
          key={mark.closure.id}
          className="absolute grid h-6 place-items-center bg-problem text-note font-semibold text-paper-raised"
          style={{ ...box(mark.box), top: mark.row * ROW_HEIGHT + 6 }}
        >
          {mark.number}
        </div>
      ))}
    </div>
  );
}

function ClosureList({ closures }: { closures: readonly ClosureMark[] }) {
  const { t } = useTranslation();
  return (
    <ul aria-label={t('chart.closures')} className="grid gap-1 border-t border-ink p-2">
      {closures.map(({ closure, number }) => (
        <li key={closure.id} className="flex items-start gap-2">
          <span aria-hidden="true" className="min-w-7 bg-problem text-center text-note font-semibold text-paper-raised">
            {number}
          </span>
          <span className="min-w-0 wrap-anywhere">
            {t('chart.closure', { from: momentText(closure.from), to: momentText(closure.to), reason: closure.reason })}
          </span>
        </li>
      ))}
    </ul>
  );
}

type LaneViewProps = Pick<ChartBehavior, 'frameWidth' | 'choose'> & BackdropProps & { lane: Lane };

function LaneView({ lane, frameWidth, choose, ...backdrop }: LaneViewProps) {
  const { t } = useTranslation();
  const { berth, bars } = lane;
  return (
    <div className="border-b border-ink">
      <Caption frameWidth={frameWidth}>
        <span className="font-chart text-body font-semibold">{t('chart.berth', { berth: berth.code })}</span>
        <span className="text-note text-ink-soft">
          {t(berth.hasShorePower ? 'chart.berthFactsPower' : 'chart.berthFacts', { length: berth.length, depth: berth.depth })}
        </span>
      </Caption>
      <div className="relative bg-water-shallow" style={{ backgroundImage: lane.water, height: lane.rows * ROW_HEIGHT + 8 }}>
        <Backdrop {...backdrop} />
        {bars.map((bar) => (
          <BarView key={`${bar.ship.kind} ${bar.ship.callId}`} bar={bar} onChoose={choose} />
        ))}
      </div>
    </div>
  );
}

export function ChartView({ frame, frameWidth, width, ticks, closures, lanes, tide, tideSummary, passable, veils, passingVessel, choose }: ChartBehavior) {
  const { t } = useTranslation();
  return (
    <section aria-label={t('board.chart')} className="min-w-0 border border-ink bg-paper-raised">
      <div ref={frame} tabIndex={0} role="group" aria-label={t('chart.frame')} className="overflow-x-auto">
        <div style={{ width }}>
          <Axis ticks={ticks} />
          {closures.length > 0 ? <ClosureMarks closures={closures} /> : null}
          <Caption frameWidth={frameWidth}>
            <span className="font-chart text-body font-semibold">{t('chart.tide')}</span>
            <span className="text-note text-ink-soft">{tideSummary}</span>
            {passingVessel === null ? null : (
              <span className="text-note wrap-anywhere">
                <span aria-hidden="true" className="chart-key mr-1 inline-block h-2 w-5 bg-water-deep" />
                {t('chart.pass', { vessel: passingVessel })}
              </span>
            )}
          </Caption>
          <div className="relative border-b border-ink" style={{ height: TIDE_HEIGHT }}>
            <Backdrop ticks={ticks} closures={closures} veils={[]} />
            <TideView width={width} drawing={tide} summary={tideSummary} passable={passable} />
          </div>
          {lanes.map((lane) => (
            <LaneView key={lane.berth.code} lane={lane} {...{ frameWidth, ticks, closures, veils, choose }} />
          ))}
        </div>
      </div>
      {closures.length > 0 ? <ClosureList closures={closures} /> : null}
    </section>
  );
}
