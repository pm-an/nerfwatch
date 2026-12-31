import { useTranslation } from 'react-i18next';
import { callElementId } from '../shared/focus';
import { formatMoment } from '../shared/time';
import { percent, type PlacedStay, type Span } from './layout';

interface StayViewProps {
  placed: PlacedStay;
  top: string;
  isSelected: boolean;
  onChoose: (callId: string) => void;
}

export function StayView({ placed, top, isSelected, onChoose }: StayViewProps) {
  const { t } = useTranslation();
  const { stay, box } = placed;
  const position = { top, left: percent(box.start), width: percent(box.end - box.start) };
  if (stay.kind === 'preview') {
    return (
      <div className="panel-in absolute h-11 text-ship-preview" style={position}>
        <ShipView placed={placed} isSelected={false} />
      </div>
    );
  }
  return (
    <button
      type="button"
      id={callElementId(stay.callId)}
      aria-label={t('board.stay', { vessel: stay.vesselName, berth: stay.berth, arrival: formatMoment(stay.arrival) })}
      aria-pressed={isSelected}
      className="absolute h-11 cursor-pointer text-ship hover:text-water-deep"
      style={position}
      onClick={() => {
        onChoose(stay.callId);
      }}
    >
      <ShipView placed={placed} isSelected={isSelected} />
    </button>
  );
}

function ShipView({ placed, isSelected }: Pick<StayViewProps, 'placed' | 'isSelected'>) {
  const { stay, box, hull, inbound, outbound, label, leavesView } = placed;
  const width = box.end - box.start;
  const within = (span: Span) => ({
    left: `${((span.start - box.start) / width) * 100}%`,
    width: `${((span.end - span.start) / width) * 100}%`,
  });
  const labelOffset = label.side === 'left' ? label.at - box.start : box.end - label.at;
  const hullTone = stay.kind === 'planned' ? 'bg-current' : 'border-2 border-current bg-paper-raised';
  return (
    <>
      <span
        className={`absolute top-0 text-note font-normal whitespace-nowrap text-ink ${isSelected ? 'underline decoration-2 underline-offset-2' : ''}`}
        style={{ [label.side]: `${(labelOffset / width) * 100}%` }}
      >
        {stay.vesselName}
      </span>
      {[inbound, outbound].map((track) =>
        track ? <span key={track.start} className="track absolute bottom-2.5 h-1" style={within(track)} /> : null,
      )}
      {hull ? (
        <span
          className={`absolute bottom-0.5 h-5 ${hullTone} ${stay.kind === 'planned' ? (leavesView ? 'hull-leaving' : 'hull') : ''}`}
          style={within(hull)}
        />
      ) : null}
    </>
  );
}
