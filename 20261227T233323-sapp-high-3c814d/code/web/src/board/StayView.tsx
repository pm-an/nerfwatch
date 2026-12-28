import type { CSSProperties } from 'react';
import { useTranslation } from 'react-i18next';
import { formatStamp } from '../harbour/time';
import type { PlacedStay, StayKind, Stretch } from './layout';

interface StayViewProps {
  placed: PlacedStay;
  chosen: boolean;
  onChoose: (id: string) => void;
}

const styles: Record<StayKind, { label: string; bar: string; transit: string }> = {
  planned: { label: 'text-ink', bar: 'bg-ship', transit: 'border-ink bg-water' },
  proposed: { label: 'text-ship-preview', bar: 'border-2 border-dashed border-ship-preview bg-paper-raised', transit: 'border-ship-preview' },
  suggested: { label: 'text-ship-preview', bar: 'border-2 border-dashed border-ship-preview bg-water', transit: 'border-ship-preview' },
};

const across = ({ left, width }: Stretch): CSSProperties => ({ left: `${String(left)}%`, width: `${String(width)}%` });

export function StayView({ placed, chosen, onChoose }: StayViewProps) {
  const { t } = useTranslation();
  const { stay, box, offset, transits, berthed } = placed;
  const style = styles[stay.kind];
  const name = t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatStamp(t, stay.arrival) });
  const common = {
    style: { marginLeft: `${String(box.left)}%`, width: `${String(box.width)}%` },
    className: 'chart-stay col-start-1 row-start-1 flex min-h-11 min-w-0 flex-col justify-center gap-0.5 rounded-chart text-left',
  };
  const drawing = (
    <>
      <span className="flex">
        {/* Gives way when the name would otherwise run off the chart. */}
        <span aria-hidden="true" style={{ flex: `0 1 ${String(offset)}%` }} />
        <span className={`max-w-full flex-none px-1 text-note font-medium wrap-anywhere ${style.label}`}>{stay.vessel}</span>
      </span>
      <span aria-hidden="true" className="relative block h-4">
        {transits.map((transit) => (
          <span key={transit.left} className={`absolute top-1 h-2 border border-dashed ${style.transit}`} style={across(transit)} />
        ))}
        {berthed ? <span className={`absolute inset-y-0 min-w-1 rounded-r-full ${style.bar}`} style={across(berthed)} /> : null}
      </span>
    </>
  );

  return stay.kind === 'planned' ? (
    <button
      type="button"
      {...common}
      className={`${common.className} cursor-pointer hover:bg-paper-raised aria-current:bg-paper-raised aria-current:ring-2 aria-current:ring-ink`}
      aria-label={name}
      aria-current={chosen ? 'true' : undefined}
      onClick={() => {
        onChoose(stay.callId);
      }}
    >
      {drawing}
    </button>
  ) : (
    <div {...common} role="img" aria-label={t(`board.${stay.kind}`, { stay: name })}>
      {drawing}
    </div>
  );
}
