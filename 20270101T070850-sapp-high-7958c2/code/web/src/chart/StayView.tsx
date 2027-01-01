import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { formatMoment } from '../shared/time';
import { ChartLabel } from './ChartLabel';
import type { ChartModel } from './chartModel';
import { toPosition } from './lanes';

interface StayViewProps {
  placed: ChartModel['rows'][number]['stays'][number];
  isSelected: boolean;
  onChoose: (callId: string) => void;
}

export function StayView({ placed, isSelected, onChoose }: StayViewProps) {
  const { t } = useTranslation();
  const { shape, label, lane } = placed;
  const { stay } = placed.item;
  const transit = `absolute ${stay.isProposed ? 'chart-proposed bg-ship-preview' : 'bg-ship'}`;
  const inside = stay.isProposed ? 'text-ship-preview' : 'text-paper-raised';
  return (
    <>
      {shape.entry ? <span aria-hidden className={`chart-bow ${transit}`} style={toPosition(shape.entry, lane)} /> : null}
      {shape.exit ? <span aria-hidden className={`chart-stern ${transit}`} style={toPosition(shape.exit, lane)} /> : null}
      {shape.body && stay.isProposed ? (
        <div className="chart-proposed absolute border-2 border-dashed border-ship-preview bg-paper-raised" style={toPosition(shape.body, lane)} />
      ) : null}
      {shape.body && !stay.isProposed ? (
        <Button
          aria-label={t('board.stay', { vessel: stay.vesselName, berth: stay.berth, arrival: formatMoment(stay.arrival) })}
          aria-current={isSelected ? 'true' : undefined}
          className="absolute min-h-0! rounded-none border-2 border-ship px-0! focus-visible:outline-ink aria-[current]:border-paper-raised"
          style={toPosition(shape.body, lane)}
          onClick={() => {
            onChoose(stay.callId);
          }}
        />
      ) : null}
      <ChartLabel placed={placed} className={label.place === 'inside' ? inside : 'text-ink'} />
    </>
  );
}
