import './chart.css';
import { useTranslation } from 'react-i18next';
import { BarView, placeOf } from './BarView';
import type { BerthRow, ChartModel } from './chartModel';
import { NotesView } from './NotesView';
import { TideView } from './TideView';

interface ChartViewProps {
  chart: ChartModel;
  onChoose: (callId: string) => void;
}

function BerthView({ berth, onChoose }: { berth: BerthRow; onChoose: ChartViewProps['onChoose'] }) {
  const { t } = useTranslation();
  return (
    <div className={`border-t border-paper-edge pb-2 ${berth.shallow ? 'bg-water-shallow/60' : 'bg-paper-raised/60'}`}>
      <h2 className="sticky left-0 w-fit max-w-[18rem] px-2 py-1">
        <span className="font-chart text-lead">{t('board.berth', { code: berth.code })}</span>
        <span className="block text-note text-ink-soft">{berth.facts}</span>
      </h2>
      <div className="chart-grid min-h-8 gap-y-1">
        {berth.bars.map((placed) =>
          placed.item.kind === 'planned' ? (
            <button
              key={placed.item.key}
              type="button"
              aria-label={placed.item.name}
              aria-pressed={placed.item.selected}
              className="cursor-pointer rounded-chart py-0.5 hover:bg-water-shallow"
              style={placeOf(placed)}
              onClick={() => {
                onChoose(placed.item.callId);
              }}
            >
              <BarView placed={placed} />
            </button>
          ) : (
            <div key={placed.item.key} className="ghost py-0.5" style={placeOf(placed)}>
              <BarView placed={placed} />
            </div>
          ),
        )}
      </div>
    </div>
  );
}

export function ChartView({ chart, onChoose }: ChartViewProps) {
  const { t } = useTranslation();
  return (
    <section
      aria-label={t('board.chart')}
      tabIndex={0}
      className="min-w-0 overflow-x-auto rounded-chart border-2 border-ink-soft bg-paper"
    >
      <div className="relative isolate min-w-[56rem]">
        <div aria-hidden="true" className="absolute inset-0 -z-10">
          {chart.ticks.map((tick) => (
            <span
              key={tick.item.key}
              className="absolute inset-y-0 border-l border-paper-edge"
              style={{ left: `${String(tick.item.start * 100)}%` }}
            />
          ))}
          {chart.closures.map((closure) => (
            <span
              key={closure.item.key}
              className="closed-water absolute inset-y-0"
              style={{
                left: `${String(closure.item.start * 100)}%`,
                width: `${String((closure.item.end - closure.item.start) * 100)}%`,
              }}
            />
          ))}
        </div>
        <NotesView notes={chart.ticks} className="font-chart text-ink-soft" />
        <TideView tide={chart.tide} />
        <div>
          <NotesView notes={chart.closures} className="bg-problem-soft text-ink" />
          {chart.berths.map((berth) => (
            <BerthView key={berth.code} berth={berth} onChoose={onChoose} />
          ))}
        </div>
      </div>
    </section>
  );
}
