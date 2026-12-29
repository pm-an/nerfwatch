import type { CSSProperties } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../time/time';
import { BAR_HEIGHT, LABEL_HEIGHT, type PlacedBar } from './layout';
import { percent } from './percent';

interface BarViewProps {
  placed: PlacedBar;
  isChosen: boolean;
  onChoose: (callId: string) => void;
}

/** A bar is open towards the time before or after the period when its visit goes on there. */
function edgeClass({ startsBefore, endsAfter }: PlacedBar): string {
  return `${startsBefore ? 'border-l-0' : 'rounded-l-chart'} ${endsAfter ? 'border-r-0' : 'chart-bow'}`;
}

export function BarView({ placed, isChosen, onChoose }: BarViewProps) {
  const { t } = useTranslation();
  const { bar, label } = placed;
  const place: CSSProperties = {
    left: `min(${percent(placed.left)}, 100% - 1.5rem)`,
    width: `max(${percent(placed.width)}, 1.5rem)`,
  };
  const anchor: CSSProperties = label.isAtEnd ? { right: percent(1 - placed.left - placed.width) } : { left: place.left };
  const shape = `absolute top-0 border-2 bg-paper-raised ${edgeClass(placed)}`;
  const stay = <span className={`absolute inset-y-0 ${bar.isPreview ? 'bg-ship-preview' : 'bg-ship'}`} style={{ left: percent(placed.stayLeft), width: percent(placed.stayWidth) }} />;
  return (
    <>
      {bar.isPreview ? (
        <div className={`chart-preview border-dashed border-ship-preview ${shape}`} style={{ ...place, height: `${BAR_HEIGHT}rem` }}>
          {stay}
        </div>
      ) : (
        <button
          type="button"
          aria-label={t('board.stay', { vessel: bar.vessel, berth: bar.berth, arrival: formatMoment(bar.arrival) })}
          aria-current={isChosen ? 'true' : undefined}
          onClick={() => {
            onChoose(bar.callId);
          }}
          className={`cursor-pointer border-ship aria-[current=true]:outline-2 aria-[current=true]:outline-offset-1 aria-[current=true]:outline-focus ${shape}`}
          style={{ ...place, height: `${BAR_HEIGHT}rem` }}
        >
          {stay}
        </button>
      )}
      {label.hasLeader ? (
        <span aria-hidden="true" className="absolute border-l border-ink" style={{ ...anchor, top: `${BAR_HEIGHT}rem`, height: `${label.line * LABEL_HEIGHT}rem` }} />
      ) : null}
      <span className={`chart-label absolute font-chart text-note ${bar.isPreview ? 'italic' : ''}`} style={{ ...anchor, top: `${BAR_HEIGHT + label.line * LABEL_HEIGHT}rem` }}>
        {bar.vessel}
      </span>
    </>
  );
}
