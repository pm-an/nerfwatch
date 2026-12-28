import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth, ClosureResponse } from '../api/schema';
import type { Span } from '../harbour/tide';
import { HOUR, formatStamp } from '../harbour/time';
import { boxFor, clip, labelShare, toLanes, type ChartStay, type Stretch } from './layout';
import { StayView } from './StayView';
import { TideView, type TideViewProps } from './TideView';
import './chart.css';

interface ChartViewProps extends Omit<TideViewProps, 'closed'> {
  berths: readonly Berth[];
  stays: readonly ChartStay[];
  closures: readonly ClosureResponse[];
  chosenId: string | undefined;
  onChoose: (id: string) => void;
}

/** A closure's reason takes at most this share of the chart before it wraps. */
const REASON_SHARE = 40;

const spanOf = (closure: ClosureResponse): Span => ({ from: Date.parse(closure.from), to: Date.parse(closure.to) });

const toStyle = ({ left, width }: Stretch) => ({ left: `${String(left)}%`, width: `${String(width)}%` });

function AxisView({ period }: { period: Span }) {
  const { t } = useTranslation();
  const ticks = Array.from({ length: 8 }, (_, index) => period.from + index * 6 * HOUR);
  return (
    <div className="grid grid-cols-8 text-note text-ink-soft">
      {ticks.map((tick) => (
        <span key={tick} className="border-l border-ink-soft pl-1">
          {formatStamp(t, tick)}
        </span>
      ))}
    </div>
  );
}

function ClosuresView({ closures, period }: Pick<ChartViewProps, 'closures' | 'period'>) {
  const { t } = useTranslation();
  return (
    <ul aria-label={t('board.closures')}>
      {closures.map((closure) => {
        const span = spanOf(closure);
        const seen = clip(span, period);
        if (!seen) {
          return null;
        }

        const box = boxFor(seen, labelShare(closure.reason, REASON_SHARE));
        return (
          <li
            key={closure.id}
            style={{ marginLeft: `${String(box.left)}%`, width: `${String(box.width)}%` }}
            className="mt-1 border-l-4 border-problem bg-problem-soft px-1 text-note wrap-anywhere"
          >
            <span className="block font-medium">{closure.reason}</span>
            <span className="block">{t('plan.window', { from: formatStamp(t, span.from), to: formatStamp(t, span.to) })}</span>
          </li>
        );
      })}
    </ul>
  );
}

type BerthViewProps = Pick<ChartViewProps, 'stays' | 'period' | 'closures' | 'chosenId' | 'onChoose'> & { berth: Berth; depthShare: number };

function BerthView({ berth, depthShare, stays, period, closures, chosenId, onChoose }: BerthViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const lanes = toLanes(
    stays.filter((stay) => stay.berth === berth.code),
    period,
  );
  return (
    <div
      role="group"
      aria-labelledby={titleId}
      // The deeper the berth, the deeper the tone.
      style={{ backgroundColor: `color-mix(in srgb, var(--color-water) ${String(depthShare)}%, var(--color-paper-raised))` }}
      className="relative border-b border-water-deep py-1"
    >
      <div aria-hidden="true" className="chart-hours absolute inset-0">
        {closures.map((closure) => {
          const seen = clip(spanOf(closure), period);
          return seen ? <div key={closure.id} className="absolute inset-y-0 bg-problem-soft" style={toStyle(seen)} /> : null;
        })}
      </div>
      <h3 id={titleId} className="sticky left-0 z-10 flex w-fit max-w-64 flex-wrap items-baseline gap-x-2 px-2 text-note">
        <span className="font-chart text-body font-medium">{t('board.berth', { code: berth.code })}</span>
        <span>{t('board.berthFacts', { length: berth.length, depth: berth.depth })}</span>
        {berth.hasShorePower ? <span>{t('board.shorePower')}</span> : null}
      </h3>
      <div className="relative min-h-11">
        {lanes.map((lane) => (
          <div key={lane.map((placed) => `${placed.stay.kind}-${placed.stay.callId}`).join()} className="grid grid-cols-1">
            {lane.map((placed) => (
              <StayView
                key={`${placed.stay.kind}-${placed.stay.callId}`}
                placed={placed}
                chosen={placed.stay.callId === chosenId}
                onChoose={onChoose}
              />
            ))}
          </div>
        ))}
      </div>
    </div>
  );
}

function LegendView({ withWindows }: { withWindows: boolean }) {
  const { t } = useTranslation();
  const entries = [
    { key: 'ship', swatch: 'bg-ship' },
    { key: 'transit', swatch: 'border border-dashed border-ink bg-water' },
    { key: 'preview', swatch: 'border-2 border-dashed border-ship-preview' },
    { key: 'closed', swatch: 'border-l-4 border-problem bg-problem-soft' },
    ...(withWindows ? [{ key: 'window', swatch: 'border-t-2 border-dashed border-ship-preview bg-ship-preview/25' }] : []),
  ];
  return (
    <ul className="flex flex-wrap gap-x-4 gap-y-1 text-note">
      {entries.map((entry) => (
        <li key={entry.key} className="flex items-center gap-1">
          <span aria-hidden="true" className={`inline-block h-3 w-5 ${entry.swatch}`} />
          {t(`legend.${entry.key}`)}
        </li>
      ))}
    </ul>
  );
}

export function ChartView(props: ChartViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const { berths, stays, closures, period, needed } = props;
  const deepest = Math.max(...berths.map((berth) => berth.depth));
  const planned = stays.some((stay) => stay.kind === 'planned');
  return (
    <section aria-labelledby={titleId} className="grid min-w-0 grid-cols-1 gap-2">
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <h2 id={titleId} className="font-chart text-lead">
          {t('board.chart')}
        </h2>
        <LegendView withWindows={needed !== undefined} />
      </div>
      {planned ? null : <p className="text-ink-soft italic">{t('board.noStays')}</p>}
      <div role="group" aria-label={t('board.timeline')} tabIndex={0} className="overflow-x-auto border border-ink bg-paper-raised">
        <div className="min-w-[80rem] p-1">
          <AxisView period={period} />
          <TideView
            points={props.points}
            period={period}
            after={props.after}
            closed={closures.map(spanOf)}
            windows={props.windows}
            needed={needed}
          />
          <ClosuresView closures={closures} period={period} />
          {berths.map((berth) => (
            <BerthView
              key={berth.code}
              berth={berth}
              depthShare={Math.round((Math.max(0, berth.depth) / deepest) * 32)}
              stays={stays}
              period={period}
              closures={closures}
              chosenId={props.chosenId}
              onChoose={props.onChoose}
            />
          ))}
        </div>
      </div>
    </section>
  );
}
