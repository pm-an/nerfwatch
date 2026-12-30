import { useTranslation } from 'react-i18next';
import { formatTime } from '../shared/time';
import { AxisView } from './AxisView';
import { BerthLabelView } from './BerthLabelView';
import { BerthRowView } from './BerthRowView';
import './chart.css';
import { chart } from './layout';
import { TideView } from './TideView';
import type { ChartProps } from './useChartBehavior';

export function ChartView(props: ChartProps) {
  const { t } = useTranslation();
  const { frame, width, rows, tide, highWater, axis, windows, closures, nowAt, chosenId, onChoose } = props;
  return (
    <section aria-label={t('board.chart')} className="chart-sheet">
      <div className="chart-names">
        <div style={{ height: `${chart.axisHeight}rem` }} />
        <div className="chart-name" style={{ height: `${chart.tideHeight}rem` }}>
          <span className="chart-code">{t('chart.tide')}</span>
        </div>
        {rows.map((row) => (
          <BerthLabelView key={row.berth.code} row={row} />
        ))}
      </div>
      <div ref={frame} className="chart-frame" tabIndex={0} role="group" aria-label={t('chart.timeline')}>
        <div className="chart-water" style={{ width: `${width}rem` }}>
          <AxisView axis={axis} />
          <TideView tide={tide} width={width} highWater={highWater} />
          <div className="chart-rows" style={{ backgroundImage: toneByDepth(tide.curve) }}>
            {axis.map(({ time, left }) => (
              <span key={time} className="chart-meridian" style={{ left: `${left}rem` }} />
            ))}
            {closures.map(({ closure, left, width: length }) => (
              <span key={closure.id} className="chart-closed" style={{ left: `${left}rem`, width: `${length}rem` }} />
            ))}
            {windows.map((window) => (
              <span key={window.from} className="chart-window" style={{ left: `${window.left}rem`, width: `${window.width}rem` }} />
            ))}
            {nowAt === null ? null : <span className="chart-now" style={{ left: `${nowAt}rem` }} />}
            {rows.map((row) => (
              <BerthRowView key={row.berth.code} row={row} chosenId={chosenId} onChoose={onChoose} />
            ))}
          </div>
          {closures.map(({ closure, left }) => (
            <p key={closure.id} className="chart-note" style={{ marginLeft: `min(${left}rem, 100% - 18rem)` }}>
              <span className="font-medium">
                {t('chart.closed', { from: formatTime(Date.parse(closure.from)), to: formatTime(Date.parse(closure.to)) })}
              </span>
              <span>{closure.reason}</span>
            </p>
          ))}
        </div>
      </div>
    </section>
  );
}

/** Lets the water behind the berths grow darker with the tide. */
function toneByDepth(points: { x: number; share: number }[]): string {
  const stops = points.map(
    ({ x, share }) => `color-mix(in srgb, var(--color-water) ${Math.round(share * 100)}%, var(--color-paper-raised)) ${x}rem`,
  );
  return stops.length > 1 ? `linear-gradient(to right, ${stops.join(', ')})` : 'none';
}
