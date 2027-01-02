import { useTranslation } from 'react-i18next';
import { formatMoment } from '../shared/time';
import type { Bar } from './model';

const looks = {
  planned: 'cursor-pointer bg-ship hover:bg-water-deep aria-[current]:border-4 aria-[current]:border-ship-preview',
  preview: 'bg-ship-preview',
  proposed: 'border-2 border-dashed border-ship-preview bg-paper-raised',
};

interface BarViewProps {
  bar: Bar;
  selected: boolean;
  onChoose: (callId: string) => void;
}

const span = (left: number, width: number) => ({ left: `${String(left)}%`, width: `${String(width)}%` });

export function BarView({ bar, selected, onChoose }: BarViewProps) {
  const { t } = useTranslation();
  const style = span(bar.extent.left, bar.extent.width);
  const className = `bar absolute inset-y-0 rounded-chart ${looks[bar.kind]}`;
  return (
    <>
      {bar.transits.map((transit) => (
        <span
          key={transit.left}
          aria-hidden="true"
          className={`absolute inset-y-1 ${bar.kind === 'planned' ? 'transit' : 'transit-preview'}`}
          style={span(transit.left, transit.width)}
        />
      ))}
      {bar.kind === 'planned' ? (
        <button
          type="button"
          className={className}
          style={style}
          aria-label={t('board.stay', { vessel: bar.vessel, berth: bar.berth, arrival: formatMoment(bar.arrival) })}
          aria-current={selected ? 'true' : undefined}
          onClick={() => { onChoose(bar.callId); }}
        />
      ) : (
        <span aria-hidden="true" className={className} style={style} />
      )}
    </>
  );
}
