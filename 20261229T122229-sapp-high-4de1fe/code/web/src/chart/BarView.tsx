import { useTranslation } from 'react-i18next';
import { formatTime } from '../shared/time';
import type { Anchor, Bar, BarKind, Span } from './layout';

export const anchorStyle = ({ side, offset }: Anchor) =>
  side === 'start' ? { marginLeft: `${String(offset)}%` } : { marginRight: `${String(offset)}%`, marginLeft: 'auto' };

// A sliver stays visible, also at the very end of the period.
const barStyle = ({ left, width }: Span) => ({
  left: `min(${String(left)}%, 100% - 4px)`,
  width: `max(${String(width)}%, 4px)`,
});

const fills: Record<BarKind, string> = {
  planned: 'bg-ship',
  proposed: 'border-2 border-dashed border-ship-preview bg-paper-raised',
  suggested: 'border-2 border-ship-preview bg-[repeating-linear-gradient(90deg,var(--color-ship-preview)_0_6px,var(--color-paper-raised)_6px_10px)]',
};

const transitFills: Record<BarKind, string> = {
  planned: 'bg-[repeating-linear-gradient(135deg,var(--color-ship)_0_2px,transparent_2px_5px)]',
  proposed: 'bg-[repeating-linear-gradient(135deg,var(--color-ship-preview)_0_2px,transparent_2px_5px)]',
  suggested: 'bg-[repeating-linear-gradient(135deg,var(--color-ship-preview)_0_2px,transparent_2px_5px)]',
};

function BarDrawing({ bar, chosen }: { bar: Bar; chosen: boolean }) {
  const { t } = useTranslation();
  return (
    <>
      <span className="block w-fit max-w-1/2 px-0.5 text-note leading-snug wrap-anywhere" style={anchorStyle(bar.label)}>
        <span className={`font-chart font-semibold ${chosen ? 'underline decoration-2' : ''}`}>{bar.vesselName}</span>
        {bar.kind === 'planned' ? null : <span className="ml-2 text-ship-preview italic">{t(`board.${bar.kind}`)}</span>}
      </span>
      <span className="relative block h-4">
        {bar.transits.map((transit) => (
          <span key={transit.left} className={`absolute inset-y-1 ${transitFills[bar.kind]}`} style={{ left: `${String(transit.left)}%`, width: `${String(transit.width)}%` }} />
        ))}
        <span
          className={`absolute inset-y-0 rounded-chart transition-all ${fills[bar.kind]} ${chosen ? 'outline-2 outline-offset-1 outline-focus' : ''}`}
          style={barStyle(bar.stay)}
        />
      </span>
    </>
  );
}

interface BarViewProps {
  bar: Bar;
  chosen: boolean;
  onChoose: (callId: string) => void;
}

/** A planned stay is a button; a stay that is only offered is a drawing. */
export function BarView({ bar, chosen, onChoose }: BarViewProps) {
  const { t } = useTranslation();
  if (bar.kind !== 'planned') {
    return (
      <div className="py-1">
        <BarDrawing bar={bar} chosen={false} />
      </div>
    );
  }
  return (
    <button
      type="button"
      data-call={bar.callId}
      aria-label={t('board.stay', { vessel: bar.vesselName, berth: bar.berth, arrival: formatTime(bar.arrival) })}
      aria-current={chosen}
      className="block w-full cursor-pointer py-1 text-left hover:bg-paper-raised/60 focus-visible:-outline-offset-2"
      onClick={() => {
        onChoose(bar.callId);
      }}
    >
      <BarDrawing bar={bar} chosen={chosen} />
    </button>
  );
}
