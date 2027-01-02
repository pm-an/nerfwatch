import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import type { Lane, PlacedItem, TimedItem } from './layout';
import type { StayKind, VisitItem } from './visits';

const hulls: Record<StayKind, string> = {
  planned: 'bg-ship',
  proposed: 'border-2 border-dashed border-ship-preview bg-paper-raised',
  suggested: 'border-2 border-ship-preview bg-paper-raised',
};

const wakes: Record<StayKind, string> = {
  planned: 'text-ship',
  proposed: 'text-ship-preview',
  suggested: 'text-ship-preview',
};

export function LabelView({ placed, lane, className = '' }: { placed: PlacedItem<TimedItem>; lane: Lane<TimedItem>; className?: string }) {
  return (
    <span
      className={`absolute top-0 flex items-center px-2 text-left text-note leading-[1.125rem] wrap-anywhere ${className}`}
      style={{ left: placed.label.left, width: placed.label.width, height: lane.height }}
    >
      {placed.item.name}
    </span>
  );
}

function ShipView({ placed, lane }: { placed: PlacedItem<VisitItem>; lane: Lane<VisitItem> }) {
  const { kind } = placed.item;
  return (
    <>
      <span className={`chart-wake ${wakes[kind]}`} style={{ left: placed.whole.left, width: placed.whole.width }} />
      {placed.stay.width > 0 ? (
        <span className={`chart-hull rounded-chart ${hulls[kind]}`} style={{ left: placed.stay.left, width: placed.stay.width }} />
      ) : null}
      <LabelView placed={placed} lane={lane} className={placed.label.isInside && kind === 'planned' ? 'text-paper-raised' : 'text-ink'} />
    </>
  );
}

interface BarViewProps {
  placed: PlacedItem<VisitItem>;
  lane: Lane<VisitItem>;
  isChosen: boolean;
  onChoose: (callId: string) => void;
}

export function BarView({ placed, lane, isChosen, onChoose }: BarViewProps) {
  const { t } = useTranslation();
  const { call, berth, arrival, kind } = placed.item;
  const style = { left: placed.outer.left, width: placed.outer.width };
  if (kind !== 'planned') {
    return (
      <div className="chart-preview absolute inset-y-0" style={style}>
        <ShipView placed={placed} lane={lane} />
      </div>
    );
  }

  return (
    <button
      type="button"
      aria-label={t('board.stay', { vessel: call.vesselName, berth, arrival: formatMoment(arrival) })}
      aria-current={isChosen}
      onClick={() => {
        onChoose(call.id);
      }}
      className="chart-bar absolute inset-y-0 cursor-pointer rounded-chart"
      style={style}
    >
      <ShipView placed={placed} lane={lane} />
    </button>
  );
}
