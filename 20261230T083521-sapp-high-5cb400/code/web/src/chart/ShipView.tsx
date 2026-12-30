import { useTranslation } from 'react-i18next';
import { formatTime } from '../shared/time';
import { percent, type Placed, type Ship, type Span } from './layout';

interface ShipProps {
  placed: Placed;
  row: number;
  selected: boolean;
  onChoose: (callId: string) => void;
}

const preview = {
  bar: 'border-2 border-dashed border-ship-preview bg-paper-raised',
  transit: 'border-ship-preview bg-[repeating-linear-gradient(135deg,var(--color-ship-preview)_0_2px,transparent_2px_5px)]',
  name: 'text-ship-preview italic',
};

const looks: Record<Ship['kind'], typeof preview> = {
  planned: {
    bar: 'bg-ship',
    transit: 'border-ink-soft bg-[repeating-linear-gradient(135deg,var(--color-ink-soft)_0_2px,transparent_2px_5px)]',
    name: '',
  },
  proposed: preview,
  suggested: preview,
};

export function ShipView({ placed, row, selected, onChoose }: ShipProps) {
  const { t } = useTranslation();
  const { ship, item } = placed;
  const look = looks[ship.kind];
  const within = (span: Span) => ({ left: percent(span.left - item.left, item.width), width: percent(span.width, item.width) });
  const style = { gridRow: row, marginLeft: percent(item.left), width: percent(item.width) };
  const className = 'ship col-start-1 block min-w-0 justify-self-start text-left';
  const content = (
    <>
      <span
        className={`block text-note leading-tight font-medium [overflow-wrap:anywhere] ${look.name}`}
        style={{ marginLeft: percent(placed.labelLeft - item.left, item.width) }}
      >
        {ship.vessel}
      </span>
      <span aria-hidden className="relative block h-5">
        <span className={`absolute inset-y-1.5 border-y ${look.transit}`} style={within(placed.inbound)} />
        <span className={`absolute inset-y-0.5 rounded-chart ${look.bar} ${selected ? 'ring-2 ring-focus' : ''}`} style={within(placed.stay)} />
        <span className={`absolute inset-y-1.5 border-y ${look.transit}`} style={within(placed.outbound)} />
      </span>
    </>
  );

  if (ship.kind !== 'planned') {
    return (
      <div className={className} style={style}>
        {content}
      </div>
    );
  }

  return (
    <button
      type="button"
      className={`${className} cursor-pointer hover:bg-water-shallow`}
      style={style}
      aria-label={t('board.stay', { vessel: ship.vessel, berth: ship.berth, arrival: formatTime(ship.arrival) })}
      aria-current={selected ? 'true' : undefined}
      onClick={() => {
        onChoose(ship.callId);
      }}
    >
      {content}
    </button>
  );
}
