import { useTranslation } from 'react-i18next';
import type { Berth } from '../api/client';
import { chartId } from '../shared/focus';
import './chart.css';
import { LaneView } from './LaneView';
import { LegendView } from './LegendView';
import type { ChartModel } from './model';
import { NotesView } from './NotesView';
import { over, percent } from './position';
import { TideView } from './TideView';

interface ChartViewProps {
  model: ChartModel;
  onSelect: (callId: string) => void;
}

/** Deeper berths are drawn in deeper tones. */
const depthTone = (berth: Berth): string =>
  berth.depth >= 8 ? 'bg-water/45' : berth.depth >= 6 ? 'bg-water-shallow' : 'bg-water-shallow/45';

export function ChartView({ model, onSelect }: ChartViewProps) {
  const { t } = useTranslation();
  return (
    <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-2">
      <section id={chartId} aria-label={t('board.chart')} tabIndex={0} className="min-w-0 overflow-x-auto rounded-chart border-4 border-double border-ink bg-paper-raised">
        <div className="min-w-[45rem] px-3 pb-3">
          <div aria-hidden="true" className="relative h-11 border-b border-ink font-chart">
            {model.axis.map((tick) => (
              <span key={tick.at} className="absolute bottom-0 border-l border-ink pl-1 text-note leading-tight" style={{ left: percent(tick.at) }}>
                <span className="block h-4 font-semibold">{tick.day}</span>
                {tick.clock}
              </span>
            ))}
          </div>
          <div className="relative">
            <div aria-hidden="true" className="absolute inset-0">
              {model.axis.map((tick) => (
                <span key={tick.at} className="absolute inset-y-0 border-l border-paper-edge" style={{ left: percent(tick.at) }} />
              ))}
              {model.closures.flat().map((closure) => (
                <span key={closure.key} className="chart-closed absolute inset-y-0" style={over(closure.mark)} />
              ))}
            </div>
            <div className="relative">
              <NotesView lanes={model.closures} className="font-semibold text-problem" />
              {model.rows.map(({ berth, lanes }) => (
                <div key={berth.code} className="border-b border-paper-edge py-1.5">
                  <p className="sticky left-0 w-fit max-w-72 text-note text-ink-soft">
                    <span className="mr-2 font-chart text-body font-semibold text-ink">{t('board.berth', { berth: berth.code })}</span>
                    {t(berth.hasShorePower ? 'board.berthFactsPower' : 'board.berthFacts', { length: berth.length, depth: berth.depth })}
                  </p>
                  <div className={`min-h-9 rounded-chart ${depthTone(berth)}`}>
                    {lanes.map((bars, lane) => (
                      <LaneView key={lane} bars={bars} onSelect={onSelect} />
                    ))}
                  </div>
                </div>
              ))}
            </div>
          </div>
          <TideView tide={model.tide} highWaters={model.highWaters} />
        </div>
      </section>
      <LegendView />
    </div>
  );
}
