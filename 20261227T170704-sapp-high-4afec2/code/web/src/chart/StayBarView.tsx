import type { CSSProperties } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../time/time';
import type { PlacedStay } from './layout';
import { laneTop } from './sizes';

interface StayBarViewProps {
  placed: PlacedStay;
  isChosen: boolean;
  onChoose: (callId: string) => void;
}

function HullView({ placed: { stay, alongside, label } }: Pick<StayBarViewProps, 'placed'>) {
  return (
    <>
      <span className="hull absolute inset-y-0" style={{ left: alongside.left, width: alongside.width }} />
      <span
        data-place={label.place}
        className="stay-name absolute px-2 text-note font-semibold"
        style={{ left: label.left, width: label.width }}
      >
        {stay.vessel}
      </span>
    </>
  );
}

export function StayBarView({ placed, isChosen, onChoose }: StayBarViewProps) {
  const { t } = useTranslation();
  const { stay, left, width, lane } = placed;
  const style: CSSProperties = { left, width, top: laneTop(lane) };
  if (stay.kind === 'proposed') {
    return (
      <div aria-hidden="true" className="bar bar-proposed absolute" style={style}>
        <HullView placed={placed} />
      </div>
    );
  }
  return (
    <button
      type="button"
      aria-label={t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatMoment(stay.arrival) })}
      aria-current={isChosen ? 'true' : undefined}
      className="bar bar-planned absolute cursor-pointer"
      style={style}
      onClick={() => { onChoose(stay.callId); }}
    >
      <HullView placed={placed} />
    </button>
  );
}
