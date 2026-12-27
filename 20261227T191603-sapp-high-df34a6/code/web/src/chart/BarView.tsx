import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { momentText } from '../shared/time';
import { ROW_HEIGHT, type Bar, type Span } from './layout';

interface BarViewProps {
  bar: Bar;
  onChoose: (callId: string) => void;
}

const BAR_HEIGHT = 28;

const tones = {
  planned: { transit: 'bg-ship', stay: 'bg-ship', inside: 'text-paper-raised' },
  proposed: {
    transit: 'border-2 border-dashed border-ship-preview bg-paper-raised',
    stay: 'border-2 border-dashed border-ship-preview bg-paper-raised',
    inside: 'text-ship-preview',
  },
};

function BarDrawing({ bar }: { bar: Bar }) {
  const { ship, box, transits, stay, label } = bar;
  const tone = tones[ship.kind];
  const within = (span: Span) => ({ left: span.left - box.left, width: span.width });
  return (
    <>
      {transits.map((transit) => (
        <span key={transit.left} className={`chart-transit absolute ${tone.transit}`} style={within(transit)} />
      ))}
      {stay ? <span className={`absolute top-0 h-7 rounded-chart ${tone.stay}`} style={within(stay)} /> : null}
      <span
        className={`absolute px-2 text-left text-note leading-7 font-semibold ${label.place === 'below' ? 'top-7 wrap-anywhere' : 'top-0 whitespace-nowrap'} ${label.place === 'inside' ? tone.inside : 'text-ink'}`}
        style={within(label)}
      >
        {ship.vessel}
      </span>
    </>
  );
}

/** A planned stay is a button that opens its call. A proposed one is only a picture: its region lists it as text. */
export function BarView({ bar, onChoose }: BarViewProps) {
  const { t } = useTranslation();
  const { ship, box, row, rows } = bar;
  const place = { left: box.left, width: box.width, top: row * ROW_HEIGHT + 8, height: (rows - 1) * ROW_HEIGHT + BAR_HEIGHT };
  const drawing: ReactNode = <BarDrawing bar={bar} />;
  if (ship.kind === 'proposed') {
    return (
      <div className="appear absolute" style={place}>
        {drawing}
      </div>
    );
  }
  return (
    <button
      type="button"
      aria-label={t('board.stay', { vessel: ship.vessel, berth: ship.berth, arrival: momentText(ship.arrival) })}
      className="chart-bar absolute cursor-pointer"
      style={place}
      onClick={() => {
        onChoose(ship.callId);
      }}
    >
      {drawing}
    </button>
  );
}
