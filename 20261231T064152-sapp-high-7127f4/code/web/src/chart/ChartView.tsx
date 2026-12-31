import './chart.css';
import { useTranslation } from 'react-i18next';
import type { Berth, BoardResponse, CallResponse } from '../api/schema';
import { formatClock, formatDay, formatMoment, hoursAfter, hoursBetween, VISIBLE_HOURS } from '../shared/time';
import { ChartKeyView } from './ChartKeyView';
import { NARROWEST_REM, percent, placeClosures, placeStays, type PlacedClosure, type Stay } from './layout';
import { StayView } from './StayView';
import { TideView } from './TideView';
import { heightAt, moveWindows, samplePeriod } from './tide';

const TICK_HOURS = 6;
const LANE_REM = 3;

interface ChartProps {
  board: BoardResponse;
  from: Date;
  readAt: Date;
  stays: readonly Stay[];
  selected: CallResponse | undefined;
  onChoose: (callId: string) => void;
}

export function ChartView({ board, from, readAt, stays, selected, onChoose }: ChartProps) {
  const { t } = useTranslation();
  const closures = placeClosures(board.closures, from);
  const windows = selected ? moveWindows(board.tides, board.rules, selected.draught, from) : [];
  const rows = board.berths.map((berth) => ({
    berth,
    placed: placeStays(stays.filter((stay) => stay.berth === berth.code), board.rules, from),
  }));
  return (
    <div className="grid gap-3">
      {/* The chart scrolls by itself on narrow screens, so the keyboard must be able to reach it. */}
      <section aria-label={t('board.chart')} tabIndex={0} className="overflow-x-auto border border-ink bg-paper-raised p-2">
        <div className="sheet relative" style={{ minWidth: `${NARROWEST_REM}rem` }}>
          <div aria-hidden className="absolute inset-0" style={{ backgroundImage: waterTone(board, from) }} />
          <ClosedWaterView closures={closures} />
          <GridView from={from} />
          <TideView tides={board.tides} from={from} readAt={readAt} windows={windows} />
          <ClosureReasonsView closures={closures} />
          {rows.map(({ berth, placed }) => (
            <div key={berth.code} className="relative border-t border-ink-soft pb-1">
              <BerthTitleView berth={berth} />
              <div className="relative" style={{ height: `${Math.max(1, ...placed.map(({ lane }) => lane + 1)) * LANE_REM}rem` }}>
                {placed.map((item) => (
                  <StayView
                    key={`${item.stay.kind}-${item.stay.callId}`}
                    placed={item}
                    top={`${item.lane * LANE_REM}rem`}
                    isSelected={item.stay.callId === selected?.id}
                    onChoose={onChoose}
                  />
                ))}
              </div>
            </div>
          ))}
        </div>
      </section>
      {rows.every(({ placed }) => placed.length === 0) ? <p className="text-ink-soft">{t('board.empty')}</p> : null}
      <ChartKeyView hasClosures={closures.length > 0} hasWindows={windows.length > 0} />
    </div>
  );
}

/** Colours the whole chart by the height of the tide, so that every bar lies in the water of its time. */
function waterTone({ tides }: BoardResponse, from: Date): string {
  const highest = Math.max(1, ...tides.map((point) => point.height));
  const stops = samplePeriod(from)
    .filter((_, index) => index % 12 === 0)
    .map((moment) => {
      const share = Math.max(0, Math.round(((heightAt(tides, moment) ?? 0) / highest) * 60));
      return `color-mix(in srgb, var(--color-water) ${share}%, var(--color-paper-raised)) ${percent(hoursBetween(from, moment))}`;
    });
  return `linear-gradient(to right, ${stops.join(', ')})`;
}

function ClosedWaterView({ closures }: { closures: readonly PlacedClosure[] }) {
  return closures.map(({ closure, span }) => (
    <div
      key={closure.id}
      aria-hidden
      className="closed-water absolute inset-y-0 border-x border-dashed border-problem"
      style={{ left: percent(span.start), width: percent(span.end - span.start) }}
    />
  ));
}

function GridView({ from }: { from: Date }) {
  const firstTick = Math.ceil(from.getTime() / (TICK_HOURS * 3_600_000)) * TICK_HOURS * 3_600_000;
  const offset = hoursBetween(from, new Date(firstTick));
  const ticks = Array.from({ length: VISIBLE_HOURS / TICK_HOURS }, (_, index) => offset + index * TICK_HOURS);
  return (
    <div className="relative h-6">
      {ticks.map((hours) => {
        const moment = hoursAfter(from, hours);
        const isMidnight = moment.getUTCHours() === 0;
        return (
          <div key={hours} className="absolute" style={{ left: percent(hours) }}>
            {/* A label that starts in the last hours would run out of the chart. */}
            {hours <= VISIBLE_HOURS - 3 ? (
              <span className={`pl-1 text-note whitespace-nowrap ${isMidnight ? 'font-medium' : ''}`}>
                {isMidnight ? formatDay(moment) : formatClock(moment)}
              </span>
            ) : null}
          </div>
        );
      })}
    </div>
  );
}

function ClosureReasonsView({ closures }: { closures: readonly PlacedClosure[] }) {
  const { t } = useTranslation();
  return closures.map(({ closure, span }) => (
    <div key={closure.id} className="relative border-t border-dashed border-problem py-1">
      <p className="w-80 text-note wrap-anywhere" style={{ marginLeft: `min(${percent(span.start)}, 100% - 20rem)` }}>
        <span className="block font-medium">{closure.reason}</span>
        <span className="block">
          {t('board.closed', { from: formatMoment(new Date(closure.from)), to: formatMoment(new Date(closure.to)) })}
        </span>
      </p>
    </div>
  ));
}

function BerthTitleView({ berth }: { berth: Berth }) {
  const { t } = useTranslation();
  const facts = t('board.berthFacts', { length: berth.length, depth: berth.depth });
  return (
    <h3 className="sticky left-0 flex w-fit items-baseline gap-2 pt-1 pl-1">
      <span className="font-chart text-lead">{t('board.berth', { berth: berth.code })}</span>{' '}
      <span className="text-note">{berth.hasShorePower ? `${facts}, ${t('board.shorePower')}` : facts}</span>
    </h3>
  );
}
