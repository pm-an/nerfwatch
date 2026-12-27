import { useTranslation } from 'react-i18next';
import { BerthRowView } from './BerthRowView';
import './chart.css';
import { inHours, LanesView, NameView } from './LanesView';
import type { Chart } from './model';
import { TideView } from './TideView';

interface ChartProps {
  chart: Chart;
  choose: (callId: string) => void;
}

export function ChartView({ chart, choose }: ChartProps) {
  const { t } = useTranslation();
  const isEmpty = chart.berths.every((row) => row.lanes.length === 0);
  return (
    <>
      <section aria-label={t('board.chart')} tabIndex={0} className="chart-window">
        <div className="chart">
          <div className="chart-axis">
            {chart.ticks.map(({ hour, text, newDay }) => (
              <span key={hour} className={newDay ? 'chart-tick chart-tick-day' : 'chart-tick'} style={inHours({ start: hour })}>
                {text}
              </span>
            ))}
          </div>
          <TideView tide={chart.tide} highWaters={chart.highWaters} passable={chart.passable?.hours ?? []} />
          <LanesView
            lanes={chart.closures}
            render={(placed) => (
              <div className="chart-closure">
                <span className="chart-closure-span" style={inHours({ start: placed.offset, length: placed.item.to - placed.item.from })} />
                <NameView {...placed} />
              </div>
            )}
          />
          {chart.berths.map((row) => (
            <BerthRowView key={row.berth.code} row={row} closed={chart.closed} choose={choose} />
          ))}
        </div>
      </section>
      {isEmpty ? <p className="text-ink-soft">{t('board.noStays')}</p> : null}
      <KeyView chart={chart} />
    </>
  );
}

function KeyView({ chart }: { chart: Chart }) {
  const { t } = useTranslation();
  return (
    <ul className="chart-key">
      <li className="chart-key-planned">{t('board.keyPlanned')}</li>
      <li className="chart-key-proposed">{t('board.keyProposed')}</li>
      <li className="chart-key-transit">{t('board.keyTransit')}</li>
      <li className="chart-key-closed">{t('board.keyClosed')}</li>
      {chart.passable ? <li className="chart-key-passable">{t('board.keyPassable', { vessel: chart.passable.vessel })}</li> : null}
    </ul>
  );
}
