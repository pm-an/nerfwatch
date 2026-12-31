import { useTranslation } from 'react-i18next';
import { formatClock, formatDay, formatMoment } from '../shared/time';
import './chart.css';
import { CHART_MIN_WIDTH, type Extent, type StayMark } from './layout';
import { TideView } from './TideView';
import type { ChartModel } from './useChartBehavior';

interface ChartViewProps {
  model: ChartModel;
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

/** Deeper water is paler, as on a sea chart. */
const depthTones = ['bg-water/55', 'bg-water-shallow', 'bg-paper-raised'];

const at = ({ left, width }: Extent) => ({ left: `${String(left)}%`, width: `${String(width)}%` });

/** Level with the middle of the bar, which lies at the bottom of its lane. */
function Transit({ extent, lane }: { extent: Extent; lane: StayMark }) {
  return extent.width > 0 ? (
    <span aria-hidden="true" className="chart-transit absolute h-3" style={{ ...at(extent), top: lane.top + lane.height - 18 }} />
  ) : null;
}

function Stay({ mark, selected, onChoose }: { mark: StayMark; selected: boolean; onChoose: (callId: string) => void }) {
  const { t } = useTranslation();
  const position = {
    left: `min(${String(mark.bar.left)}%, 100% - 0.25rem)`,
    width: `max(${String(mark.bar.width)}%, 0.25rem)`,
    top: mark.top,
    height: mark.height,
  };
  const content = (
    <>
      <span
        className={`chart-name absolute top-0 text-note leading-[18px] ${mark.labelSide === 'left' ? 'left-0 text-left' : 'right-0 text-right'}`}
        style={{ width: 'max-content', maxWidth: mark.labelWidth }}
      >
        {mark.proposed ? <span className="sr-only">{t('board.proposed')} </span> : null}
        {mark.vessel}
      </span>
      <span
        aria-hidden="true"
        className={`absolute inset-x-0 bottom-0.5 h-5 rounded-chart ${
          mark.proposed ? 'border-2 border-dashed border-ship-preview bg-paper-raised' : selected ? 'bg-water-deep' : 'bg-ship'
        }`}
      />
    </>
  );

  return (
    <>
      <Transit extent={mark.inbound} lane={mark} />
      <Transit extent={mark.outbound} lane={mark} />
      {mark.proposed ? (
        <div className="chart-item absolute font-medium text-ship-preview" style={position}>
          {content}
        </div>
      ) : (
        <button
          type="button"
          className="chart-item absolute cursor-pointer text-ink"
          style={position}
          aria-current={selected ? true : undefined}
          aria-label={t('board.stay', { vessel: mark.vessel, berth: mark.berth, arrival: formatMoment(mark.arrival) })}
          onClick={() => { onChoose(mark.callId); }}
        >
          {content}
        </button>
      )}
    </>
  );
}

function Closures({ closures }: { closures: ChartModel['closures'] }) {
  const { t } = useTranslation();
  return closures.map((closure) => (
    <div key={closure.id} className="relative pt-1">
      <span aria-hidden="true" className="chart-closed relative block h-2" style={{ marginLeft: `${String(closure.extent.left)}%`, width: `max(${String(closure.extent.width)}%, 0.25rem)` }} />
      <p className="sticky left-0 w-fit max-w-[min(100%,18rem)] px-1 text-note [overflow-wrap:anywhere] sm:max-w-xl">
        <span className="font-semibold text-problem">{closure.reason}</span>{' '}
        <span className="text-ink-soft">
          {t('board.closed', { from: formatMoment(Date.parse(closure.from)), to: formatMoment(Date.parse(closure.to)) })}
        </span>
      </p>
    </div>
  ));
}

export function ChartView({ model, selectedId, onChoose }: ChartViewProps) {
  const { t } = useTranslation();
  return (
    <section aria-label={t('board.chart')} className="border-2 border-ink bg-paper-raised">
      {model.empty ? <p className="border-b border-paper-edge px-3 py-2 text-ink-soft">{t('board.noStays')}</p> : null}
      <div className="overflow-x-auto" role="group" aria-label={t('board.timeline')} tabIndex={0}>
        <div className="relative" style={{ minWidth: CHART_MIN_WIDTH }}>
          <div className="relative h-7 border-b border-ink">
            {model.ticks.map((tick) =>
              tick.x < 93 ? (
                <span key={tick.moment} className="absolute top-1 border-l border-ink pl-1 font-chart text-note" style={{ left: `${String(tick.x)}%` }}>
                  {new Date(tick.moment).getUTCHours() === 0 ? formatDay(tick.moment) : formatClock(tick.moment)}
                </span>
              ) : null,
            )}
          </div>
          <Closures closures={model.closures} />
          <div className="relative">
            {model.berths.map((berth) => (
              <div key={berth.code} className={`border-b border-paper-edge ${depthTones[Math.min(berth.depthRank, depthTones.length - 1)] ?? ''}`}>
                <h2 className="sticky left-0 z-10 w-fit px-2 pt-1 font-chart text-note">
                  <span className="font-semibold">{t('board.berth', { code: berth.code })}</span>{' '}
                  <span className="text-ink">
                    {t('board.berthFacts', { length: berth.length, depth: berth.depth })}
                    {berth.hasShorePower ? <span>{`, ${t('board.shorePower')}`}</span> : null}
                  </span>
                </h2>
                <div className="relative z-10 my-1" style={{ height: berth.height }}>
                  {berth.marks.map((mark) => (
                    <Stay key={mark.key} mark={mark} selected={mark.callId === selectedId} onChoose={onChoose} />
                  ))}
                </div>
              </div>
            ))}
            <div aria-hidden="true" className="pointer-events-none absolute inset-0">
              {model.ticks.map((tick) => (
                <span key={tick.moment} className="absolute inset-y-0 border-l border-dashed border-ink-soft/30" style={{ left: `${String(tick.x)}%` }} />
              ))}
              {model.closures.map((closure) => (
                <span key={closure.id} className="chart-closed absolute inset-y-0 opacity-20" style={at(closure.extent)} />
              ))}
            </div>
          </div>
          <TideView tide={model.tide} />
        </div>
      </div>
      {model.tide.needed === null ? null : <p className="border-t border-paper-edge px-3 py-2 text-note">{t('board.tideNeeded')}</p>}
    </section>
  );
}
