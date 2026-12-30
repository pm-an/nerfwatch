import './chart.css';
import { useTranslation } from 'react-i18next';
import type { Closure } from '../api/client';
import { PERIOD_HOURS, type LoadedBoard } from '../api/queries';
import { formatTime, HOUR } from '../shared/time';
import { AxisView } from './AxisView';
import { BerthView } from './BerthView';
import { marksIn, percent, position, spanBetween, TRACK_WIDTH, type Ship } from './layout';
import { TideView, type Water } from './TideView';

const REASON_WIDTH = 320;

interface ChartProps {
  board: LoadedBoard;
  ships: Ship[];
  now: number;
  water: Water | null;
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

export function ChartView({ board, ships, now, water, selectedId, onChoose }: ChartProps) {
  const { t } = useTranslation();
  const { from } = board;
  const closures = board.closures.filter(
    (closure) => Date.parse(closure.from) < from + PERIOD_HOURS * HOUR && Date.parse(closure.to) > from,
  );
  return (
    <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-2">
      <section aria-label={t('board.chart')} tabIndex={0} className="overflow-x-auto border-4 border-double border-ink-soft bg-paper-raised px-2">
        <div className="relative min-w-[60rem]">
          <OverlayView from={from} closures={closures} />
          <div className="relative">
            <AxisView from={from} />
            <TideView tides={board.tides} from={from} now={now} water={water} />
            {closures.map((closure) => (
              <ReasonView key={closure.id} closure={closure} from={from} />
            ))}
            {board.berths.map((berth) => (
              <BerthView key={berth.code} berth={berth} ships={ships} from={from} selectedId={selectedId} onChoose={onChoose} />
            ))}
          </div>
        </div>
      </section>
      <LegendView />
    </div>
  );
}

function OverlayView({ from, closures }: { from: number; closures: Closure[] }) {
  return (
    <div aria-hidden className="pointer-events-none absolute inset-0">
      {marksIn(from).map((at) => (
        <span key={at} className="absolute inset-y-0 border-l border-paper-edge" style={{ left: percent(position(at, from)) }} />
      ))}
      {closures.map((closure) => {
        const span = spanBetween(Date.parse(closure.from), Date.parse(closure.to), from);
        return (
          <span
            key={closure.id}
            className="absolute inset-y-0 border-x-2 border-problem bg-[repeating-linear-gradient(135deg,var(--color-problem-soft)_0_8px,transparent_8px_16px)]"
            style={{ left: percent(span.left), width: percent(span.width) }}
          />
        );
      })}
    </div>
  );
}

/** Each closure has a line of its own, so that reasons never run into each other. */
function ReasonView({ closure, from }: { closure: Closure; from: number }) {
  const { t } = useTranslation();
  const left = Math.min(position(Date.parse(closure.from), from), TRACK_WIDTH - REASON_WIDTH);
  return (
    <p
      className="mb-1 border-l-4 border-problem bg-problem-soft px-2 text-note [overflow-wrap:anywhere]"
      style={{ marginLeft: percent(left), width: percent(REASON_WIDTH) }}
    >
      <span className="block font-medium">{closure.reason}</span>
      <span className="block">{t('plan.window', { from: formatTime(closure.from), to: formatTime(closure.to) })}</span>
    </p>
  );
}

function LegendView() {
  const { t } = useTranslation();
  const entries = [
    { label: t('board.legendPlanned'), swatch: 'h-3 bg-ship' },
    { label: t('board.legendTransit'), swatch: 'h-2 bg-[repeating-linear-gradient(135deg,var(--color-ink-soft)_0_2px,transparent_2px_5px)]' },
    { label: t('board.legendProposed'), swatch: 'h-3 border-2 border-dashed border-ship-preview' },
    { label: t('board.legendClosed'), swatch: 'h-3 border-x-2 border-problem bg-problem-soft' },
  ];
  return (
    <ul aria-label={t('board.legend')} className="flex flex-wrap gap-x-4 gap-y-1 text-note">
      {entries.map((entry) => (
        <li key={entry.label} className="flex items-center gap-2">
          <span aria-hidden className={`inline-block w-6 ${entry.swatch}`} />
          {entry.label}
        </li>
      ))}
    </ul>
  );
}
