import './chart.css';
import { useId, type Ref } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMetres } from '../shared/formatNumber';
import { formatMoment } from '../shared/time';
import { AxisView } from './AxisView';
import { BackdropView } from './BackdropView';
import { BerthRowsView } from './BerthRowsView';
import { ChannelView } from './ChannelView';
import { ClosureNotesView } from './ClosureNotesView';
import { LegendView } from './LegendView';
import { RowLabelsView } from './RowLabelsView';
import { TideView } from './TideView';
import type { Chart } from './useChartBehavior';

interface HarbourChartViewProps {
  chart: Chart;
  /** Tells the chart how much room there is for the time axis. */
  timelineRef: Ref<HTMLDivElement>;
  chosenCall: string | undefined;
  headingRef: Ref<HTMLHeadingElement>;
  onChoose: (callId: string) => void;
}

export function HarbourChartView({ chart, timelineRef, chosenCall, headingRef, onChoose }: HarbourChartViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  const summaryId = useId();
  const { nextHighWater } = chart;
  const rows = chart.berths.length + 4;
  return (
    <section aria-labelledby={headingId} className="grid min-w-0 gap-3">
      <div className="flex flex-wrap items-baseline justify-between gap-x-6 gap-y-1">
        <h2 id={headingId} ref={headingRef} tabIndex={-1} className="font-chart text-lead">
          {t('board.chart')}
        </h2>
        <p id={summaryId} className="text-ink-soft">
          {nextHighWater
            ? t('board.tideSummary', { height: formatMetres(nextHighWater.height), time: formatMoment(nextHighWater.at) })
            : t('board.noTide')}
        </p>
      </div>
      <div className="p-1">
        <div className="chart-frame grid grid-cols-[6.5rem_minmax(0,1fr)] bg-paper-raised" style={{ gridTemplateRows: `repeat(${rows}, auto)` }}>
          <RowLabelsView chart={chart} rows={rows} />
          <div
            ref={timelineRef}
            role="group"
            aria-label={t('board.timeline')}
            tabIndex={0}
            className="chart-timeline relative col-start-2 border-l border-ink"
            style={{ gridRow: `1 / ${rows + 1}` }}
          >
            <BackdropView chart={chart} />
            <AxisView chart={chart} />
            <ClosureNotesView chart={chart} />
            <BerthRowsView chart={chart} chosenCall={chosenCall} onChoose={onChoose} />
            <ChannelView chart={chart} />
            <TideView chart={chart} summaryId={summaryId} />
          </div>
        </div>
      </div>
      <LegendView hasChosenShip={chart.windows !== null} />
    </section>
  );
}
