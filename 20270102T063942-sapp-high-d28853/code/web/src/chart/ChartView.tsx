import { useTranslation } from 'react-i18next';
import { formatClock, formatDay } from '../shared/time';
import { BerthRowView } from './BerthRowView';
import './chart.css';
import { CHART_WIDTH, type ChartModel } from './model';
import { TideView } from './TideView';

interface ChartViewProps {
  chart: ChartModel;
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

const at = (left: number) => `${String(left)}%`;

/** The water behind the berths, darker where the tide stands higher. */
function waterTone(water: ChartModel['tide']['water']) {
  const stops = water.map(
    (point) => `color-mix(in srgb, var(--color-water) ${String(Math.round(point.depth * 60))}%, var(--color-paper)) ${at(point.left)}`,
  );
  return stops.length > 1 ? `linear-gradient(to right, ${stops.join(', ')})` : 'none';
}

function AxisView({ ticks }: { ticks: ChartModel['ticks'] }) {
  return (
    <div className="relative h-11 font-chart text-note">
      {ticks.map((tick) => (
        <span key={tick.at} className="absolute bottom-0 grid border-l border-ink-soft pl-1 leading-tight" style={{ left: at(tick.left) }}>
          {tick.newDay ? <span className="font-bold">{formatDay(tick.at)}</span> : null}
          <span>{formatClock(tick.at)}</span>
        </span>
      ))}
    </div>
  );
}

function WindowsView({ windows }: { windows: NonNullable<ChartModel['windows']> }) {
  const { t } = useTranslation();
  return (
    <div className="pb-2">
      <p className="sticky left-0 w-fit text-note">{t('board.water', { vessel: windows.vessel })}</p>
      <div className="relative h-2 bg-paper-edge" aria-hidden="true">
        {windows.extents.map((extent) => (
          <span key={extent.left} className="absolute inset-y-0 bg-ship-preview" style={{ left: at(extent.left), width: at(extent.width) }} />
        ))}
      </div>
    </div>
  );
}

function ClosuresView({ closures }: { closures: ChartModel['closures'] }) {
  return (
    <>
      {closures.map((closure) => (
        <span
          key={closure.id}
          aria-hidden="true"
          className="closed-water absolute inset-y-0"
          style={{ left: at(closure.extent.left), width: at(closure.extent.width) }}
        />
      ))}
      {closures.map((closure) => (
        <div key={closure.id} className="relative flex py-1">
          <span style={{ flex: `0 1 ${at(closure.extent.left)}` }} />
          <p className="max-w-full flex-none border border-problem bg-paper-raised px-1 text-note text-problem [overflow-wrap:anywhere]">
            {closure.reason}
          </p>
        </div>
      ))}
    </>
  );
}

export function ChartView({ chart, selectedId, onChoose }: ChartViewProps) {
  const { t } = useTranslation();
  return (
    <section aria-label={t('board.chart')} className="min-w-0 rounded-chart border border-ink bg-paper-raised">
      <div role="group" aria-label={t('board.scroll')} tabIndex={0} className="overflow-x-auto p-2">
        <div style={{ minWidth: CHART_WIDTH }}>
          <AxisView ticks={chart.ticks} />
          <TideView tide={chart.tide} />
          {chart.windows ? <WindowsView windows={chart.windows} /> : null}
          <div className="relative" style={{ backgroundImage: waterTone(chart.tide.water) }}>
            <ClosuresView closures={chart.closures} />
            {chart.rows.map((row) => (
              <BerthRowView key={row.berth.code} row={row} selectedId={selectedId} onChoose={onChoose} />
            ))}
          </div>
        </div>
      </div>
    </section>
  );
}
