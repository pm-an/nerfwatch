import './chart.css';
import { useTranslation } from 'react-i18next';
import { formatDay, formatHour } from '../shared/time';
import { BerthView } from './BerthView';
import type { ChartModel } from './chartModel';
import { ClosureView } from './ClosureView';
import { TideView } from './TideView';
import { waterTone } from './waterTone';

interface ChartViewProps {
  chart: ChartModel;
  chosenCallId: string | undefined;
  onChoose: (callId: string) => void;
}

export function ChartView({ chart, chosenCallId, onChoose }: ChartViewProps) {
  const { t } = useTranslation();
  return (
    <section
      aria-label={t('board.chart')}
      tabIndex={0}
      className="sea-chart overflow-x-auto border-2 border-ink bg-paper-raised p-1 focus-visible:outline-offset-0"
    >
      <div className="relative min-w-[60rem] border border-ink">
        <TimeScale ticks={chart.ticks} />
        <TideView tide={chart.tide} />
        <div className="relative" style={waterTone(chart.tide.tones)}>
          <Bands chart={chart} />
          {chart.closureLanes.length > 0 ? (
            <div className="relative border-t border-ink py-1">
              <p className="sticky left-0 w-fit px-2 text-note">{t('board.closures')}</p>
              {chart.closureLanes.map((lane) => (
                <div key={lane[0]?.id} className="grid grid-cols-1">
                  {lane.map((closure) => (
                    <ClosureView key={closure.id} closure={closure} />
                  ))}
                </div>
              ))}
            </div>
          ) : null}
          {chart.berths.map((row) => (
            <BerthView key={row.berth.code} row={row} chosenCallId={chosenCallId} onChoose={onChoose} />
          ))}
        </div>
      </div>
    </section>
  );
}

function TimeScale({ ticks }: Pick<ChartModel, 'ticks'>) {
  return (
    <div className="border-b border-ink">
      <div className="relative h-10">
        {ticks.map(({ at, x, startsDay }) => (
          <p key={at} className="absolute bottom-0 border-l border-ink pl-1 text-note leading-tight whitespace-nowrap" style={{ left: `${x}%` }}>
            {startsDay ? <span className="block font-chart font-bold">{formatDay(at)}</span> : null}
            <span className="block">{formatHour(at)}</span>
          </p>
        ))}
      </div>
      <div className="scale-frame h-1.5 border-t border-ink bg-size-[25%_100%]" aria-hidden="true" />
    </div>
  );
}

function Bands({ chart }: { chart: ChartModel }) {
  const closed = chart.closureLanes.flat();
  return (
    <div className="absolute inset-0" aria-hidden="true">
      {chart.passable.map(({ left, width }) => (
        <div key={left} className="passable-water surfacing absolute inset-y-0" style={{ left: `${left}%`, width: `${width}%` }} />
      ))}
      {closed.map(({ id, band }) => (
        <div key={id} className="closure-band absolute inset-y-0" style={{ left: `${band.left}%`, width: `${band.width}%` }} />
      ))}
    </div>
  );
}
