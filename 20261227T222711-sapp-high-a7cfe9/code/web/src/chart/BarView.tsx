import { useTranslation } from 'react-i18next';
import type { Bar } from './chartModel';
import { inFlow, overlay } from './position';

interface BarViewProps {
  bar: Bar;
  selected: boolean;
  onSelect: (callId: string) => void;
}

const looks = {
  planned: { stay: 'top-0 h-4 bg-ship', transit: 'top-1 h-2 border border-ship bg-paper-raised' },
  proposed: { stay: 'top-0 h-4 border-2 border-dashed border-ship-preview bg-paper-raised', transit: 'top-1 h-2 border border-dashed border-ship-preview bg-paper-raised' },
};

function DrawingView({ bar }: { bar: Bar }) {
  // A name longer than the reserved room wraps inside it.
  const wrapping = bar.vessel.length > 30 ? 'break-all' : 'whitespace-nowrap';
  const side = bar.anchor === 'start' ? 'text-left' : 'text-right';
  const look = bar.proposed ? looks.proposed : looks.planned;
  return (
    <>
      <span className={`block text-note font-medium ${wrapping} ${side} ${bar.proposed ? 'text-ship-preview' : 'text-ink'}`}>{bar.vessel}</span>
      <span className="relative block h-4" aria-hidden="true">
        {bar.parts.map((part, index) => (
          <span key={index} className={`absolute min-w-1 rounded-chart ${look[part.kind]}`} style={overlay(part.span)} />
        ))}
      </span>
    </>
  );
}

export function BarView({ bar, selected, onSelect }: BarViewProps) {
  const { t } = useTranslation();
  const named = { vessel: bar.vessel, berth: bar.berth, arrival: bar.arrival };
  return bar.proposed ? (
    <span role="img" aria-label={t('board.proposedStay', named)} className="col-start-1 row-start-1 block self-start py-1" style={inFlow(bar.extent)}>
      <DrawingView bar={bar} />
    </span>
  ) : (
    <button
      type="button"
      aria-label={t('board.stay', named)}
      aria-current={selected || undefined}
      className="col-start-1 row-start-1 block cursor-pointer self-start rounded-chart py-1 aria-current:bg-paper-raised aria-current:shadow-md"
      style={inFlow(bar.extent)}
      onClick={() => {
        onSelect(bar.callId);
      }}
    >
      <DrawingView bar={bar} />
    </button>
  );
}
