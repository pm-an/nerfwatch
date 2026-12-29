import { useTranslation } from 'react-i18next';
import { formatMoment } from '../time';
import type { Bar } from './layout';

export const LANE_HEIGHT = 3;

interface BarViewProps {
  bar: Bar;
  selected: boolean;
  onSelect: (callId: string) => void;
}

export function BarView({ bar, selected, onSelect }: BarViewProps) {
  const { t } = useTranslation();
  const box = { left: `${bar.left}%`, width: `${bar.width}%`, top: `${bar.lane * LANE_HEIGHT}rem` };
  const content = (
    <>
      <span className={`block whitespace-nowrap px-1 text-note leading-5 ${bar.alignRight ? 'text-right' : 'text-left'} ${selected ? 'font-bold underline' : ''}`}>
        {bar.vessel}
      </span>
      <span className="relative block h-4">
        {([['bar-transit', bar.inbound], ['bar-body', bar.body], ['bar-transit', bar.outbound]] as const).map(([tone, part], index) =>
          part.width > 0 ? (
            <span key={index} className={`absolute inset-y-0 ${tone}`} style={{ left: `${part.left}%`, width: `${part.width}%` }} />
          ) : null,
        )}
      </span>
    </>
  );

  return bar.kind === 'preview' ? (
    <div className="bar bar-preview absolute text-ship-preview" style={box}>
      {content}
    </div>
  ) : (
    <button
      type="button"
      id={`stay-${bar.callId}`}
      className="bar absolute block cursor-pointer rounded-chart py-0.5"
      style={box}
      aria-label={t('board.stay', { vessel: bar.vessel, berth: bar.berth, arrival: formatMoment(bar.arrival) })}
      aria-current={selected ? 'true' : undefined}
      onClick={() => {
        onSelect(bar.callId);
      }}
    >
      {content}
    </button>
  );
}
