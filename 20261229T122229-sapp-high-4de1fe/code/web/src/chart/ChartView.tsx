import { useTranslation } from 'react-i18next';
import { anchorStyle, BarView } from './BarView';
import type { BerthRow, ClosureMark, Depth, Tick } from './layout';
import { TideView } from './TideView';
import type { ChartModel } from './useChartBehavior';

const tints: Record<Depth, string> = { deep: 'bg-paper-raised/70', middle: 'bg-water-shallow/70', shallow: 'bg-water/60' };

function AxisView({ ticks }: { ticks: Tick[] }) {
  return (
    <div className="relative h-10 border-b border-ink-soft font-chart text-note" aria-hidden="true">
      {ticks.map((tick) => (
        <span key={tick.position} className="absolute bottom-0 grid border-l border-ink-soft pl-1 leading-tight whitespace-nowrap" style={{ left: `${String(tick.position)}%` }}>
          <span className="font-semibold">{tick.day}</span>
          <span>{tick.clock}</span>
        </span>
      ))}
    </div>
  );
}

function ClosuresView({ closures }: { closures: ClosureMark[] }) {
  const { t } = useTranslation();
  if (closures.length === 0) {
    return null;
  }
  return (
    <ul aria-label={t('board.closures')} className="relative py-1">
      {closures.map((closure) => (
        <li key={closure.id}>
          <p className="w-fit max-w-1/2 border-l-4 border-problem bg-problem-soft px-2 text-note wrap-anywhere" style={anchorStyle(closure.label)}>
            {closure.reason}
          </p>
        </li>
      ))}
    </ul>
  );
}

interface BerthViewProps {
  row: BerthRow;
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

function BerthView({ row, chosenId, onChoose }: BerthViewProps) {
  const { t } = useTranslation();
  const { berth, bars } = row;
  return (
    <div className={`relative min-h-20 border-b border-paper-edge pb-1 ${tints[row.depth]}`}>
      <h2 className="sticky left-0 w-fit px-2 pt-1 text-note">
        <span className="font-chart text-body font-bold">{t('board.berth', { code: berth.code })}</span>{' '}
        <span className="text-ink">{t('board.berthFacts', { length: berth.length, depth: berth.depth })}</span>
        {berth.hasShorePower ? <span className="ml-2 text-ink italic">{t('board.shorePower')}</span> : null}
      </h2>
      {bars.map((bar) => (
        <BarView key={bar.key} bar={bar} chosen={bar.callId === chosenId} onChoose={onChoose} />
      ))}
      {bars.length === 0 ? <p className="sticky left-0 w-fit px-2 py-2 text-note italic">{t('board.quiet')}</p> : null}
    </div>
  );
}

export function ChartView({ rows, closures, tide, ticks, chosenId, onChoose }: ChartModel) {
  const { t } = useTranslation();
  return (
    <section aria-label={t('board.chart')} className="min-w-0 rounded-chart border border-ink bg-paper-raised">
      <div className="overflow-x-auto" tabIndex={0}>
        <div className="relative min-w-[72rem]">
          <AxisView ticks={ticks} />
          <TideView {...tide} />
          <div className="relative isolate">
            <div className="absolute inset-0 -z-10" aria-hidden="true">
              {closures.map((closure) => (
                <span key={closure.id} className="absolute inset-y-0 bg-problem-soft" style={{ left: `${String(closure.span.left)}%`, width: `${String(closure.span.width)}%` }} />
              ))}
              {ticks.map((tick) => (
                <span key={tick.position} className="absolute inset-y-0 border-l border-paper-edge" style={{ left: `${String(tick.position)}%` }} />
              ))}
            </div>
            <ClosuresView closures={closures} />
            {rows.map((row) => (
              <BerthView key={row.berth.code} row={row} chosenId={chosenId} onChoose={onChoose} />
            ))}
          </div>
        </div>
      </div>
    </section>
  );
}
