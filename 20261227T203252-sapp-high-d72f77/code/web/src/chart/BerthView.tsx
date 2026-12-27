import { useTranslation } from 'react-i18next';
import type { Berth } from '../api/client';
import type { Period } from '../time';
import { BarView } from './BarView';
import { toLanes, type Bar } from './layout';

interface BerthViewProps {
  berth: Berth;
  period: Period;
  bars: readonly Bar[];
  selectedId: string | undefined;
  onChoose: (id: string) => void;
}

/** The deeper the berth, the deeper the tone. */
const tone = (depth: number) => `color-mix(in srgb, var(--color-water) ${String(Math.round(Math.min(depth, 10) * 4))}%, transparent)`;

export function BerthView({ berth, period, bars, selectedId, onChoose }: BerthViewProps) {
  const { t } = useTranslation();
  const lanes = toLanes(bars, period);
  return (
    <div className="relative border-b border-ink-soft pb-2" style={{ backgroundColor: tone(berth.depth) }}>
      <h2 className="sticky left-0 flex w-max items-baseline gap-x-3 px-2 pt-1">
        <span className="font-chart text-lead">{t('board.berth', { code: berth.code })}</span>
        <span className="text-note">{t('board.berthSize', { length: berth.length, depth: berth.depth })}</span>
        {berth.hasShorePower ? <span className="text-note">{t('board.shorePower')}</span> : null}
      </h2>
      {lanes.length === 0 ? <p className="sticky left-0 w-max px-2 py-2 text-note">{t('board.noStays')}</p> : null}
      {lanes.map((lane) => (
        <div key={lane[0]?.key} className="grid grid-cols-1 pt-1">
          {lane.map((bar) => (
            <BarView key={bar.key} bar={bar} period={period} selected={bar.callId === selectedId} onChoose={onChoose} />
          ))}
        </div>
      ))}
    </div>
  );
}
