import { useTranslation } from 'react-i18next';
import type { ChartModel } from './chartModel';
import { StayView } from './StayView';

interface BerthViewProps {
  row: ChartModel['berths'][number];
  chosenCallId: string | undefined;
  onChoose: (callId: string) => void;
}

export function BerthView({ row, chosenCallId, onChoose }: BerthViewProps) {
  const { t } = useTranslation();
  const { code, length, depth, hasShorePower } = row.berth;
  const facts = [t('board.berthSize', { length, depth: depth.toFixed(1) }), ...(hasShorePower ? [t('board.shorePower')] : [])];
  return (
    <div className="relative border-t border-ink pb-2">
      <p className="sticky left-0 w-fit px-2 pt-1">
        <span className="font-chart text-lead font-bold">{t('board.berth', { berth: code })}</span>{' '}
        <span className="text-note">{facts.join(', ')}</span>
      </p>
      {row.lanes.length === 0 ? <p className="sticky left-0 w-fit px-2 py-2 text-note">{t('board.free')}</p> : null}
      {row.lanes.map((lane) => (
        <div key={lane[0]?.callId} className="grid grid-cols-1">
          {lane.map((stay) => (
            <StayView
              key={`${stay.callId}-${String(stay.isProposed)}`}
              stay={stay}
              isChosen={stay.callId === chosenCallId}
              onChoose={onChoose}
            />
          ))}
        </div>
      ))}
    </div>
  );
}
