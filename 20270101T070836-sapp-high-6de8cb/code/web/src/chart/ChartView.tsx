import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { formatClock, formatDate } from '../shared/time';
import { BarView } from './BarView';
import { labelStyle, spanStyle } from './layout';
import { TideView } from './TideView';
import type { ChartModel } from './useChartBehavior';

function Row({ heading, children, closures }: { heading: ReactNode; children: ReactNode; closures?: ChartModel['closures'] }) {
  return (
    <div className="grid grid-cols-[6.5rem_minmax(0,1fr)] border-t border-paper-edge first:border-t-0">
      <div className="min-w-0 px-2 py-1 text-note">{heading}</div>
      <div className="relative min-w-0 border-l border-paper-edge">
        {closures?.map((closure) => (
          <span key={closure.id} aria-hidden="true" className="absolute inset-y-0 bg-problem-soft" style={spanStyle(closure.span)} />
        ))}
        <div className="relative">{children}</div>
      </div>
    </div>
  );
}

function Axis({ ticks }: { ticks: ChartModel['ticks'] }) {
  return (
    <div className="relative h-11 text-note text-ink-soft">
      {ticks.map((tick) => (
        <span key={tick.at} className="absolute inset-y-0 border-l border-paper-edge pl-1" style={{ left: `${String(tick.left)}%` }}>
          <span className="block">{formatClock(tick.at)}</span>
          {new Date(tick.at).getUTCHours() === 0 ? <span className="block font-medium text-ink">{formatDate(tick.at)}</span> : null}
        </span>
      ))}
    </div>
  );
}

function BerthHeading({ berth }: { berth: ChartModel['berths'][number] }) {
  const { t } = useTranslation();
  return (
    <>
      <span className="block font-chart text-body font-semibold">{t('board.berthName', { berth: berth.code })}</span>
      <span className="block text-ink-soft">{t('board.berthSize', { length: berth.length, depth: berth.depth })}</span>
      {berth.hasShorePower ? <span className="block text-ink-soft">{t('board.power')}</span> : null}
    </>
  );
}

function Legend() {
  const { t } = useTranslation();
  const entries = [
    { key: 'legendStay', swatch: 'h-3 bg-ship' },
    { key: 'legendTransit', swatch: 'h-1.5 bg-water-deep' },
    { key: 'legendPreview', swatch: 'h-3 border-2 border-dashed border-ship-preview' },
    { key: 'legendWindow', swatch: 'h-2 bg-ship-preview' },
  ] as const;
  return (
    <ul aria-label={t('board.legend')} className="flex flex-wrap gap-x-4 gap-y-1 text-note text-ink-soft">
      {entries.map((entry) => (
        <li key={entry.key} className="flex items-center gap-2">
          <span aria-hidden="true" className={`inline-block w-6 ${entry.swatch}`} />
          {t(`board.${entry.key}`)}
        </li>
      ))}
    </ul>
  );
}

export function ChartView({ chart, onChoose }: { chart: ChartModel; onChoose: (callId: string) => void }) {
  const { t } = useTranslation();
  const { closures } = chart;
  return (
    <div className="grid min-w-0 gap-2">
      <section aria-label={t('board.chart')} tabIndex={0} className="overflow-x-auto border border-ink-soft bg-paper-raised">
        <div className="min-w-[52rem]">
          <Row heading={t('board.timeZone')}>
            <Axis ticks={chart.ticks} />
          </Row>
          <Row heading={t('board.tideRow')} closures={closures}>
            <TideView tide={chart.tide} />
          </Row>
          {closures.length > 0 ? (
            <Row heading={t('board.closures')} closures={closures}>
              {closures.map((closure) => (
                <p key={closure.id} className="py-1 text-note font-medium" style={labelStyle(closure.span)}>
                  <span className="block px-1">{closure.reason}</span>
                </p>
              ))}
            </Row>
          ) : null}
          {chart.berths.map((berth) => (
            <Row key={berth.code} heading={<BerthHeading berth={berth} />} closures={closures}>
              {berth.bars.map((bar) => (
                <BarView key={`${bar.kind}-${bar.callId}`} bar={bar} chosen={bar.callId === chart.chosenId} onChoose={onChoose} />
              ))}
              {berth.bars.length === 0 ? <p className="px-2 py-2 text-note text-ink-soft">{t('board.noStays')}</p> : null}
            </Row>
          ))}
        </div>
      </section>
      <Legend />
    </div>
  );
}
