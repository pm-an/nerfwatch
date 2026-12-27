import type { CSSProperties } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import type { PlacedStay, Span } from './layout';

export const laneHeight = 44;

interface ShipViewProps {
  placed: PlacedStay;
  width: number;
  isChosen: boolean;
  onChoose: (callId: string) => void;
}

/** One stay with its transits: a button for a planned stay, a drawing for a proposed one. */
export function ShipView({ placed, width, isChosen, onChoose }: ShipViewProps) {
  const { t } = useTranslation();
  const { stay, bar, label, lane } = placed;
  const edge = label === 'left' ? { right: width - bar.left - bar.width } : { left: bar.left };
  const position = { ...edge, top: lane * laneHeight + 6, height: laneHeight - 12 };
  const className = `ship absolute flex items-center gap-1 text-note font-semibold whitespace-nowrap ${label === 'left' ? 'flex-row-reverse' : ''}`;
  const content = (
    <>
      <HullView placed={placed} />
      {label === 'inside' ? null : <span className="rounded-chart bg-paper-raised px-1 text-ink">{stay.vessel}</span>}
    </>
  );
  return stay.isProposal ? (
    <div className={`${className} ship-preview`} style={position}>
      {content}
    </div>
  ) : (
    <button
      type="button"
      id={`call-${stay.id}`}
      aria-label={t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatMoment(stay.arrival) })}
      aria-current={isChosen}
      className={`${className} cursor-pointer ${isChosen ? 'ship-chosen' : ''}`}
      style={position}
      onClick={() => {
        onChoose(stay.id);
      }}
    >
      {content}
    </button>
  );
}

function HullView({ placed }: { placed: PlacedStay }) {
  const { bar, inbound, alongside, outbound, label, stay } = placed;
  const within = (span: Span): CSSProperties => ({ left: span.left - bar.left, width: span.width });
  const leavesInView = outbound.width > 0;
  return (
    <span className="relative block h-full shrink-0" style={{ width: bar.width }}>
      {[inbound, outbound].map((transit, index) =>
        transit.width > 0 ? <span key={index} className="ship-transit absolute top-1/4 h-1/2" style={within(transit)} /> : null,
      )}
      {alongside.width > 0 ? (
        <span className={`ship-hull absolute flex h-full items-center px-2 ${leavesInView ? 'ship-bow' : ''}`} style={within(alongside)}>
          {label === 'inside' ? stay.vessel : null}
        </span>
      ) : null}
    </span>
  );
}
