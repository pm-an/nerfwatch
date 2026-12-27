import type { CSSProperties } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../time/time';
import type { ChartBar } from './chartModel';

interface ShipViewProps {
  bar: ChartBar;
  isChosen: boolean;
  onChoose: (callId: string) => void;
}

const laneRem = 3.5;

export function lanesHeight(laneCount: number): string {
  return `${laneCount * laneRem}rem`;
}

/** The name starts below the bow, or further to the left where it would run off the end of the chart. */
function placeName({ left, labelRem }: ChartBar): CSSProperties {
  return { left: `min(-2px, calc(${100 - left}cqw - ${labelRem}rem))` };
}

export function ShipView({ bar, isChosen, onChoose }: ShipViewProps) {
  const { t } = useTranslation();
  const className = [
    'ship',
    bar.isProposed && 'ship-proposed',
    bar.startsEarlier && 'ship-starts-earlier',
    bar.endsLater && 'ship-ends-later',
    isChosen && 'ship-chosen',
  ]
    .filter(Boolean)
    .join(' ');
  const style = { left: `${bar.left}%`, width: `${bar.width}%`, top: `calc(${lanesHeight(bar.lane)} + 0.5rem)` };
  const drawing = (
    <>
      <span className="ship-transit" style={{ width: `${bar.inbound}%` }} />
      <span className="ship-hull" />
      <span className="ship-transit" style={{ width: `${bar.outbound}%` }} />
      <span className="ship-name text-note" style={placeName(bar)}>
        {bar.call.vesselName}
      </span>
    </>
  );
  return bar.isProposed ? (
    <div className={className} style={style}>
      {drawing}
    </div>
  ) : (
    <button
      type="button"
      className={className}
      style={style}
      aria-current={isChosen}
      aria-label={t('board.stay', { vessel: bar.call.vesselName, berth: bar.berth, arrival: formatMoment(bar.arrival) })}
      onClick={() => {
        onChoose(bar.call.id);
      }}
    >
      {drawing}
    </button>
  );
}
