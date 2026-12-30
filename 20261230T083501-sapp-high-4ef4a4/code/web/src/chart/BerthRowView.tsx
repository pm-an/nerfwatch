import { useTranslation } from 'react-i18next';
import { formatTime } from '../shared/time';
import { type Bar, chart, type Part } from './layout';
import type { BerthRow } from './useChartBehavior';

interface BerthRowViewProps {
  row: BerthRow;
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function BerthRowView({ row, chosenId, onChoose }: BerthRowViewProps) {
  const { t } = useTranslation();
  return (
    <div className="chart-row" style={{ height: `${row.height}rem` }}>
      {row.bars.map((bar) => {
        const { callId, vessel, berth, arrival, isProposed } = bar.stay;
        const style = {
          left: `${bar.left}rem`,
          width: `${bar.width}rem`,
          top: `${chart.rowPadding / 2 + bar.lane * chart.laneHeight}rem`,
        };
        return isProposed ? (
          <div key={`${callId}-proposed`} className="chart-bar chart-bar-proposed" style={style}>
            <BarDrawing bar={bar} />
          </div>
        ) : (
          <button
            key={callId}
            type="button"
            className="chart-bar chart-bar-planned"
            style={style}
            aria-label={t('board.stay', { vessel, berth, arrival: formatTime(arrival) })}
            aria-current={callId === chosenId ? 'true' : undefined}
            onClick={() => {
              onChoose(callId);
            }}
          >
            <BarDrawing bar={bar} />
          </button>
        );
      })}
    </div>
  );
}

const place = ({ left, width }: Part) => ({ left: `${left}rem`, width: `${width}rem` });

function BarDrawing({ bar }: { bar: Bar }) {
  return (
    <>
      <span className="chart-vessel">{bar.stay.vessel}</span>
      <span className="chart-transit" style={place(bar.wayIn)} />
      <span className="chart-ship" style={place(bar.ship)} />
      <span className="chart-transit" style={place(bar.wayOut)} />
    </>
  );
}
