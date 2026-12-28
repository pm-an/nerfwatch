import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import type { ShipBar } from './layout';

interface ShipViewProps {
  bar: ShipBar;
  isChosen: boolean;
  onChoose: (callId: string) => void;
}

/** One ship at a berth: the stay with the name below it, and a track through the channel at both ends. */
export function ShipView({ bar, isChosen, onChoose }: ShipViewProps) {
  const { t } = useTranslation();
  const place =
    bar.namedFrom === 'start' ? { left: `${bar.stay.left}cqw` } : { right: `${100 - bar.stay.left - bar.stay.width}cqw` };
  const box = { ...place, top: `${bar.top}rem`, width: `max(${bar.stay.width}cqw, ${bar.nameWidth}rem)` };
  const boxClass = `surface absolute grid ${bar.namedFrom === 'start' ? 'justify-items-start text-left' : 'justify-items-end text-right'}`;
  const drawing = (
    <>
      <HullView bar={bar} />
      <span className={`max-w-full text-note leading-5 text-ink wrap-anywhere ${bar.namedFrom === 'end' ? 'pr-1' : ''}`}>{bar.vessel}</span>
    </>
  );
  return (
    <>
      {bar.transits.map((transit) => (
        <span
          key={transit.left}
          aria-hidden="true"
          className={`track absolute h-0.5 ${bar.isPlanned ? 'text-ship' : 'text-ship-preview'}`}
          style={{ left: `${transit.left}cqw`, width: `${transit.width}cqw`, top: `${bar.top + 0.6875}rem` }}
        />
      ))}
      {bar.isPlanned ? (
        <button
          type="button"
          className={`${boxClass} cursor-pointer rounded-chart ${isChosen ? 'underline decoration-2 underline-offset-2' : ''}`}
          style={box}
          aria-label={t('board.stay', { vessel: bar.vessel, berth: bar.berth, arrival: formatMoment(bar.arrival) })}
          aria-current={isChosen}
          onClick={() => {
            onChoose(bar.callId);
          }}
        >
          {drawing}
        </button>
      ) : (
        <div className={boxClass} style={box}>
          {drawing}
        </div>
      )}
    </>
  );
}

function HullView({ bar }: { bar: ShipBar }) {
  const width = `${bar.stay.width}cqw`;
  if (bar.isPlanned) {
    return <span className={`block h-6 bg-ship ${bar.endsAfter ? '' : 'hull'}`} style={{ width }} />;
  }
  return (
    <span
      className={`block h-6 border-y-2 border-dashed border-ship-preview bg-paper-raised ${bar.startsBefore ? '' : 'border-l-2'} ${bar.endsAfter ? '' : 'border-r-2'}`}
      style={{ width }}
    />
  );
}
