import { useTranslation } from 'react-i18next';
import { BarView } from './BarView';
import type { Bar, BerthRow } from './model';

interface BerthRowViewProps {
  row: BerthRow;
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

const keyOf = (bar: Bar) => `${bar.kind}-${bar.callId}`;

export function BerthRowView({ row, selectedId, onChoose }: BerthRowViewProps) {
  const { t } = useTranslation();
  const { berth, lanes } = row;
  return (
    <div className="relative min-h-16 border-t border-ink-soft pb-2">
      <p className="sticky left-0 w-fit bg-paper-raised px-2 text-note">
        <span className="font-chart text-body font-bold">{t('board.berth', { berth: berth.code })}</span>{' '}
        <span>{t('board.berthFacts', { length: berth.length, depth: berth.depth })}</span>{' '}
        {berth.hasShorePower ? <span>{t('board.shorePower')}</span> : null}
      </p>
      {lanes.map((lane) => (
        <div key={lane.map(keyOf).join()} className="mt-1 grid grid-cols-[minmax(0,1fr)] gap-y-1">
          {lane.map((bar) => (
            <span key={keyOf(bar)} aria-hidden={bar.kind === 'planned'} className="col-start-1 row-start-1 flex items-end">
              <span style={{ flex: `0 1 ${String(bar.extent.left)}%` }} />
              <span className="max-w-full flex-none bg-paper-raised px-1 text-note font-medium [overflow-wrap:anywhere]">{bar.vessel}</span>
            </span>
          ))}
          <div className="relative row-start-2 h-6">
            {lane.map((bar) => (
              <BarView key={keyOf(bar)} bar={bar} selected={bar.callId === selectedId} onChoose={onChoose} />
            ))}
          </div>
        </div>
      ))}
    </div>
  );
}
