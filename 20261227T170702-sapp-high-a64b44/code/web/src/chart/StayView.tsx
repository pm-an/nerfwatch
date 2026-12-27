import { useTranslation } from 'react-i18next';
import { formatTime } from '../shared/time';
import type { StayBar } from './chartModel';
import type { Extent } from './lanes';

interface StayViewProps {
  stay: StayBar;
  isChosen: boolean;
  onChoose: (callId: string) => void;
}

const place = ({ left, width }: Extent) => ({ left: `${left}%`, width: `${width}%` });

export function StayView({ stay, isChosen, onChoose }: StayViewProps) {
  const { t } = useTranslation();
  const box = 'col-start-1 row-start-1 block min-w-0 self-start py-1';
  const position = { marginLeft: `${stay.box.left}%`, width: `${stay.box.width}%` };
  if (stay.isProposed) {
    return (
      <div className={`surfacing text-ship-preview ${box}`} style={position}>
        <Hull stay={stay} />
        <VesselName stay={stay} suffix={t('board.proposed')} />
      </div>
    );
  }
  return (
    <button
      type="button"
      aria-label={t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatTime(stay.arrival) })}
      aria-pressed={isChosen}
      onClick={() => {
        onChoose(stay.callId);
      }}
      className={`cursor-pointer rounded-chart text-ship hover:underline ${isChosen ? 'bg-paper-raised underline' : ''} ${box}`}
      style={position}
    >
      <Hull stay={stay} />
      <VesselName stay={stay} />
    </button>
  );
}

function Hull({ stay }: { stay: StayBar }) {
  const bow = stay.outbound ? 'hull-with-bow' : '';
  return (
    <span className="relative block h-6" aria-hidden="true">
      {stay.inbound ? <span className="wake absolute top-2 h-2" style={place(stay.inbound)} /> : null}
      {stay.outbound ? <span className="wake absolute top-2 h-2" style={place(stay.outbound)} /> : null}
      {stay.alongside ? (
        <span className={`absolute inset-y-0 ${stay.isProposed ? 'hull-proposed' : 'hull'} ${bow}`} style={place(stay.alongside)} />
      ) : null}
    </span>
  );
}

function VesselName({ stay, suffix }: { stay: StayBar; suffix?: string }) {
  return (
    <span className={`block px-0.5 leading-tight font-medium wrap-anywhere text-ink ${stay.endsWithView ? 'text-right' : 'text-left'}`}>
      {stay.vessel}
      {suffix ? <span className="block text-note font-normal">{suffix}</span> : null}
    </span>
  );
}
