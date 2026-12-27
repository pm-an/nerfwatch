import './chart.css';
import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Berth } from '../api/schema';
import { chartId } from '../shared/elementIds';
import { chartWidth, type Bar, type BarKind, type Chart, type Mark, type Position, type Row, type TideDrawing } from './chartModel';

interface HarbourChartViewProps {
  chart: Chart;
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

const headClass = 'h-14';
const channelClass = 'h-12 border-t border-ink';
const tideClass = 'h-40 border-t border-ink';

const stayTones: Record<BarKind, string> = {
  planned: 'bg-ship',
  proposed: 'bg-ship-preview',
  preview: 'border-2 border-dashed border-ship-preview bg-paper-raised',
};

const transitTones: Record<BarKind, string> = {
  planned: 'bg-ship',
  proposed: 'bg-ship-preview',
  preview: 'bg-ship-preview',
};

function place({ left, width }: Position) {
  return { left: `${left}%`, width: `${width}%` };
}

function Hull({ bar }: { bar: Bar }) {
  return (
    <>
      <span className="absolute inset-x-0 top-0 text-left">
        <span className="absolute text-note leading-5 font-medium whitespace-nowrap text-ink" style={{ left: -bar.labelShift }}>
          {bar.vessel}
        </span>
      </span>
      <span className={`absolute inset-x-0 top-7.5 h-1 ${transitTones[bar.kind]}`} />
      <span className={`absolute top-5.5 h-5 rounded-chart ${stayTones[bar.kind]}`} style={place(bar.stay)} />
    </>
  );
}

function BarView({ bar, isSelected, onChoose }: { bar: Bar; isSelected: boolean; onChoose: (callId: string) => void }) {
  const { t } = useTranslation();
  const style = { ...place(bar.whole), top: bar.top };
  if (bar.kind !== 'planned') {
    return (
      <div className="chart-arriving absolute h-11" style={style}>
        <Hull bar={bar} />
      </div>
    );
  }

  return (
    <button
      type="button"
      aria-label={t('board.stay', { vessel: bar.vessel, berth: bar.berth, arrival: bar.arrival })}
      aria-pressed={isSelected}
      onClick={() => {
        onChoose(bar.callId);
      }}
      className="absolute h-11 cursor-pointer rounded-chart hover:outline-2 hover:outline-ink aria-pressed:outline-2 aria-pressed:outline-ink focus-visible:outline-focus"
      style={style}
    >
      <Hull bar={bar} />
    </button>
  );
}

function BerthLabel({ berth, height }: { berth: Berth; height: number }) {
  const { t } = useTranslation();
  return (
    <div className="border-t border-ink py-1 pr-2 text-note" style={{ height }}>
      <h3 className="font-chart text-lead leading-6">{berth.code}</h3>
      <p>{t('chart.length', { length: berth.length })}</p>
      <p>{t('chart.depth', { depth: berth.depth })}</p>
      {berth.hasShorePower ? <p>{t('chart.power')}</p> : null}
    </div>
  );
}

function RowView({ row, selectedId, onChoose }: { row: Row; selectedId: string | undefined; onChoose: (callId: string) => void }) {
  return (
    <div className="relative border-t border-ink" style={{ height: row.height }}>
      {row.bars.map((bar) => (
        <BarView key={bar.key} bar={bar} isSelected={bar.callId === selectedId} onChoose={onChoose} />
      ))}
    </div>
  );
}

function Labels({ marks, className }: { marks: Mark[]; className: string }) {
  return marks.map((mark) => (
    <span key={mark.key} className={`absolute whitespace-nowrap ${className}`} style={{ left: `${mark.left}%` }}>
      {mark.label}
    </span>
  ));
}

function TimeAxis({ chart }: { chart: Chart }) {
  return (
    <div className={`relative ${headClass}`}>
      <Labels marks={chart.days} className="top-0 pl-1 font-chart leading-6" />
      <Labels marks={chart.hours} className="top-6 pl-1 text-note leading-5 text-ink-soft" />
      <div className="absolute inset-x-0 bottom-0 h-2 overflow-hidden border-x border-t border-ink bg-paper-raised">
        {chart.scale.map((part) => (
          <span key={part.left} className="absolute inset-y-0 bg-ink" style={place(part)} />
        ))}
      </div>
    </div>
  );
}

function Channel({ windows }: { windows: Position[] }) {
  return (
    <div className={`relative bg-paper-raised ${channelClass}`}>
      {windows.map((window) => (
        <span key={window.left} className="absolute inset-y-2 bg-water-deep" style={place(window)} />
      ))}
    </div>
  );
}

function TideStrip({ tide, windows, summaryId }: { tide: TideDrawing | undefined; windows: Position[]; summaryId: string }) {
  const { t } = useTranslation();
  const id = useId();
  if (!tide) {
    return <p className={`px-3 py-4 ${tideClass}`}>{t('chart.noTide')}</p>;
  }

  return (
    <div className={`relative ${tideClass}`}>
      <svg
        role="img"
        aria-label={t('board.tide')}
        aria-describedby={summaryId}
        viewBox="0 0 100 100"
        preserveAspectRatio="none"
        className="absolute inset-x-0 top-7 h-25 w-full overflow-visible"
      >
        <clipPath id={`${id}-windows`}>
          {windows.map((window) => (
            <rect key={window.left} x={window.left} y={0} width={window.width} height={100} />
          ))}
        </clipPath>
        <path d={tide.area} className="fill-water" />
        <path d={tide.area} className="fill-water-deep" clipPath={`url(#${id}-windows)`} />
        <path d={tide.line} className="fill-none stroke-ink" strokeWidth={1.5} vectorEffect="non-scaling-stroke" />
        {tide.neededAt === undefined ? null : (
          <path d={`M0,${tide.neededAt}H100`} className="stroke-ink" strokeDasharray="4 4" vectorEffect="non-scaling-stroke" />
        )}
      </svg>
      {tide.marks.map((mark) => (
        <span
          key={mark.key}
          className={`absolute text-note leading-5 whitespace-nowrap ${mark.isHigh ? 'top-1 font-medium' : 'bottom-1 text-ink-soft'}`}
          style={{ left: `${mark.left}%`, marginLeft: -mark.labelShift }}
        >
          {mark.label}
        </span>
      ))}
    </div>
  );
}

function Legend() {
  const { t } = useTranslation();
  return (
    <p className="flex flex-wrap gap-x-5 gap-y-1 text-note">
      {(['planned', 'preview', 'proposed'] as const).map((kind) => (
        <span key={kind} className="inline-flex items-center gap-2">
          <span className={`h-3 w-6 rounded-chart ${stayTones[kind]}`} />
          {t(`chart.${kind}`)}
        </span>
      ))}
      <span className="inline-flex items-center gap-2">
        <span className="chart-closed h-3 w-6" />
        {t('chart.closed')}
      </span>
    </p>
  );
}

function Closures({ closures }: { closures: Chart['closures'] }) {
  const { t } = useTranslation();
  const id = useId();
  return closures.length === 0 ? null : (
    <div className="border-l-4 border-problem pl-3">
      <h3 id={id} className="font-medium">
        {t('chart.closures')}
      </h3>
      <ul aria-labelledby={id}>
        {closures.map((closure) => (
          <li key={closure.key} className="wrap-anywhere">
            {t('chart.closure', { ...closure })}
          </li>
        ))}
      </ul>
    </div>
  );
}

export function HarbourChartView({ chart, selectedId, onChoose }: HarbourChartViewProps) {
  const { t } = useTranslation();
  const summaryId = useId();
  const hasSelection = selectedId !== undefined;
  return (
    <section id={chartId} tabIndex={-1} aria-label={t('board.chart')} className="grid min-w-0 grid-cols-1 content-start gap-3">
      <div className="flex border-2 border-ink bg-paper-raised">
        <div className="w-26 shrink-0 border-r border-ink pl-2">
          <div className={headClass} />
          {hasSelection ? <p className={`text-note leading-5 ${channelClass}`}>{t('chart.channel')}</p> : null}
          {chart.rows.map((row) => (
            <BerthLabel key={row.berth.code} berth={row.berth} height={row.height} />
          ))}
          <h3 className={`py-1 font-chart text-lead ${tideClass}`}>{t('chart.tide')}</h3>
        </div>
        <div tabIndex={0} role="group" aria-label={t('chart.scroller')} className="min-w-0 grow overflow-x-auto focus-visible:-outline-offset-2">
          <div className="relative overflow-hidden" style={{ minWidth: chartWidth }}>
            <TimeAxis chart={chart} />
            {hasSelection ? <Channel windows={chart.windows} /> : null}
            <div className="relative">
              <div className="absolute inset-0">
                {chart.rows.map((row) => (
                  <div key={row.berth.code} style={{ height: row.height, background: row.water }} />
                ))}
              </div>
              {chart.closures.map((closure) => (
                <div key={closure.key} className="chart-closed absolute inset-y-0" style={place(closure)} />
              ))}
              {chart.hours.map((mark) => (
                <span key={mark.key} className="absolute inset-y-0 border-l border-ink-soft/25" style={{ left: `${mark.left}%` }} />
              ))}
              {chart.rows.map((row) => (
                <RowView key={row.berth.code} row={row} selectedId={selectedId} onChoose={onChoose} />
              ))}
            </div>
            <TideStrip tide={chart.tide} windows={chart.windows} summaryId={summaryId} />
          </div>
        </div>
      </div>
      {chart.tide?.next ? <p id={summaryId}>{t('board.tideSummary', chart.tide.next)}</p> : null}
      <Closures closures={chart.closures} />
      <Legend />
    </section>
  );
}
