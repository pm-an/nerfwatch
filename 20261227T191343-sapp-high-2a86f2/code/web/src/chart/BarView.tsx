import { useTranslation } from 'react-i18next';
import { formatTime } from '../shared/time';
import type { Bar } from './layout';

interface BarViewProps {
  bar: Bar;
  top: number;
  isChosen: boolean;
  choose: (callId: string) => void;
}

const barClass = 'absolute h-7 text-left text-note font-semibold whitespace-nowrap';

function nameTone({ stay, name }: Bar): string {
  if (name.isInside && !stay.isProposed) {
    return 'text-paper-raised';
  }
  return stay.isProposed ? 'bg-paper-raised text-ship-preview' : 'bg-paper-raised text-ink';
}

function ShipView({ bar }: { bar: Bar }) {
  const { stay, visit, hull, name } = bar;
  return (
    <>
      <span
        className={`absolute top-1/2 border-t-2 border-dashed ${stay.isProposed ? 'border-ship-preview' : 'border-ship'}`}
        style={{ left: visit.left, width: visit.width }}
      />
      {hull.width > 0 ? (
        <span
          className={`absolute inset-y-0 rounded-l-chart rounded-r-full border-2 ${
            stay.isProposed ? 'border-ship-preview bg-paper-raised' : 'border-ship bg-ship'
          }`}
          style={{ left: hull.left, width: hull.width }}
        />
      ) : null}
      <span className={`absolute top-1 px-1 leading-5 ${nameTone(bar)}`} style={{ left: name.left }}>
        {stay.vessel}
      </span>
    </>
  );
}

export function BarView({ bar, top, isChosen, choose }: BarViewProps) {
  const { t } = useTranslation();
  const { stay, box } = bar;
  const place = { left: box.left, width: box.width, top };
  return stay.isProposed ? (
    <div className={`${barClass} surfacing`} style={place}>
      <ShipView bar={bar} />
    </div>
  ) : (
    <button
      type="button"
      aria-label={t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatTime(stay.arrival) })}
      aria-current={isChosen ? 'true' : undefined}
      onClick={() => {
        choose(stay.callId);
      }}
      className={`${barClass} cursor-pointer hover:outline-2 hover:outline-offset-2 hover:outline-water-deep aria-[current]:outline-2 aria-[current]:outline-offset-2 aria-[current]:outline-ship focus-visible:outline-focus`}
      style={place}
    >
      <ShipView bar={bar} />
    </button>
  );
}
