import { useTranslation } from 'react-i18next';
import { AxisView } from './AxisView';
import { BarView, LANE_HEIGHT } from './BarView';
import './chart.css';
import type { ChartModel } from './model';
import { TideView } from './TideView';

interface HarbourChartViewProps {
  chart: ChartModel;
  selectedId: string | undefined;
  onSelect: (callId: string) => void;
}

function BerthRowView({ berth, selectedId, onSelect }: { berth: ChartModel['berths'][number] } & Omit<HarbourChartViewProps, 'chart'>) {
  const { t } = useTranslation();
  return (
    <div className="plot-grid border-b border-paper-edge">
      <div className="py-2 pr-2">
        <h2 className="font-chart text-lead">{t('berth.name', { berth: berth.code })}</h2>
        <p className="text-note text-ink-soft">{t('berth.length', { length: berth.length })}</p>
        <p className="text-note text-ink-soft">{t('berth.depth', { depth: berth.depth })}</p>
        {berth.hasShorePower ? <p className="text-note text-ink-soft">{t('berth.power')}</p> : null}
      </div>
      <div className="relative my-2" style={{ minHeight: `${Math.max(berth.lanes, 1) * LANE_HEIGHT}rem` }}>
        {berth.bars.map((bar) => (
          <BarView key={bar.key} bar={bar} selected={bar.callId === selectedId} onSelect={onSelect} />
        ))}
      </div>
    </div>
  );
}

export function HarbourChartView({ chart, selectedId, onSelect }: HarbourChartViewProps) {
  const { t } = useTranslation();
  return (
    // Focusable so that the keyboard can scroll it on narrow screens.
    <section aria-label={t('board.chart')} tabIndex={0} className="min-w-0 overflow-x-auto border-2 border-ink bg-paper-raised px-2 pb-2">
      <div className="relative min-w-max">
        <div className="pointer-events-none absolute inset-y-0 right-0 left-28" aria-hidden="true">
          {chart.windows.map((window) => (
            <div key={window.left} className="window-band absolute inset-y-0" style={{ left: `${window.left}%`, width: `${window.width}%` }} />
          ))}
          {chart.closures.map((closure) => (
            <div key={closure.id} className="closure-band absolute inset-y-0" style={{ left: `${closure.left}%`, width: `${closure.width}%` }} />
          ))}
          {chart.now === undefined ? null : <div className="absolute inset-y-0 border-l-2 border-focus" style={{ left: `${chart.now}%` }} />}
        </div>
        <div className="relative">
          <div className="plot-grid">
            <span />
            <div>
              <AxisView from={chart.from} />
              {chart.closures.map((closure) => (
                <div key={closure.id} className="flex py-0.5">
                  <span className="shrink-0" style={{ flexBasis: `min(${closure.left}%, calc(100% - 16rem))` }} />
                  <p className="min-w-0 wrap-anywhere border-l-4 border-problem bg-problem-soft px-2 text-note">{closure.reason}</p>
                </div>
              ))}
            </div>
          </div>
          <div className="plot-grid">
            <span className="self-end pb-1 text-note text-ink-soft" aria-hidden="true">
              {t('board.tide')}
            </span>
            <TideView from={chart.from} tides={chart.tides} highs={chart.highs} nextHigh={chart.nextHigh} />
          </div>
          {chart.berths.map((berth) => (
            <BerthRowView key={berth.code} berth={berth} selectedId={selectedId} onSelect={onSelect} />
          ))}
        </div>
      </div>
    </section>
  );
}
