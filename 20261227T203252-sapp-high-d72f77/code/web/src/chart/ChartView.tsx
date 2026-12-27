import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Board, Call } from '../api/client';
import { formatMoment, type Period } from '../time';
import { AxisView } from './AxisView';
import { BackdropView } from './BackdropView';
import { BerthView } from './BerthView';
import { ClosuresView } from './ClosuresView';
import { chartWidth, isInView, type Bar } from './layout';
import { TideView } from './TideView';
import { highWaters, neededTide, passingWindows, rulesAt, tideCurve } from './water';

interface ChartProps {
  board: Board;
  period: Period;
  now: number;
  bars: readonly Bar[];
  selected: Call | undefined;
  onChoose: (id: string) => void;
}

interface CaptionProps {
  summaryId: string;
  next: { at: number; height: number } | undefined;
  vessel: string | undefined;
}

function CaptionView({ summaryId, next, vessel }: CaptionProps) {
  const { t } = useTranslation();
  return (
    <div className="grid gap-1 border-t border-ink-soft px-3 py-2 text-note">
      <p id={summaryId} className="font-medium">
        {next ? t('board.tideSummary', { height: next.height, time: formatMoment(next.at) }) : t('board.tideUnknown')}
      </p>
      <p className="flex flex-wrap gap-x-4 gap-y-1 text-ink-soft">
        <span className="legend-planned">{t('legend.planned')}</span>
        <span className="legend-transit">{t('legend.transit')}</span>
        <span className="legend-preview">{t('legend.preview')}</span>
        {vessel === undefined ? null : <span className="legend-passing">{t('legend.passing', { vessel })}</span>}
      </p>
    </div>
  );
}

export function ChartView({ board, period, now, bars, selected, onChoose }: ChartProps) {
  const { t } = useTranslation();
  const summaryId = useId();
  const curve = tideCurve(board.tides, period);
  const highs = highWaters(board.tides);
  // "Next" is counted from now while the period includes it, and from its start otherwise.
  const reference = now >= period.from && now < period.to ? now : period.from;
  const inForce = rulesAt(board.rules, period.from);
  const closures = board.closures.filter((closure) => Date.parse(closure.from) < period.to && Date.parse(closure.to) > period.from);
  const visible = bars.filter((bar) => isInView(bar, period));
  return (
    <div className="chart-frame min-w-0 bg-paper-raised">
      <section aria-label={t('board.chart')} tabIndex={0} className="overflow-x-auto">
        <div style={{ minWidth: `${String(chartWidth)}rem` }}>
          <AxisView period={period} />
          <TideView
            period={period}
            curve={curve}
            highs={highs}
            needed={selected && inForce ? neededTide(inForce, selected.draught) : undefined}
            summaryId={summaryId}
          />
          <div className="relative">
            <BackdropView
              period={period}
              closures={closures}
              windows={selected ? passingWindows(curve, board.rules, selected.draught) : []}
            />
            <ClosuresView period={period} closures={closures} />
            {board.berths.map((berth) => (
              <BerthView
                key={berth.code}
                berth={berth}
                period={period}
                bars={visible.filter((bar) => bar.berth === berth.code)}
                selectedId={selected?.id}
                onChoose={onChoose}
              />
            ))}
          </div>
        </div>
      </section>
      <CaptionView summaryId={summaryId} next={highs.find((high) => high.at >= reference)} vessel={selected?.vesselName} />
    </div>
  );
}
