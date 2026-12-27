import { useTranslation } from 'react-i18next';
import { BarView } from './BarView';
import type { Row } from './chartModel';

const NAME_LINE = 18;
// The bar, the gap above it and the space around the lane.
const LANE_PADDING = 38;

interface BerthRowViewProps {
  row: Row;
  selectedId: string | undefined;
  onSelect: (callId: string) => void;
}

export function BerthRowView({ row, selectedId, onSelect }: BerthRowViewProps) {
  const { t } = useTranslation();
  const { berth, depthTone, lanes } = row;
  return (
    <div className="relative border-t border-paper-edge">
      <div
        aria-hidden
        className="absolute inset-0 -z-20"
        style={{
          backgroundColor: `color-mix(in srgb, var(--color-water) ${String(Math.round(depthTone * 50))}%, var(--color-water-shallow))`,
        }}
      />
      <h2 className="sticky left-0 w-fit max-w-[75vw] px-1 pt-1 font-chart text-body">
        <span className="font-bold">{t('chart.berth', { berth: berth.code })}</span>{' '}
        <span className="text-note">
          {t('chart.berthFacts', { length: berth.length, depth: berth.depth })}{' '}
          {t(berth.hasShorePower ? 'chart.power' : 'chart.noPower')}
        </span>
      </h2>
      {lanes.map((lane, index) => (
        <div
          key={lane.bars[0]?.callId ?? index}
          className="relative"
          style={{ height: lane.nameLines * NAME_LINE + LANE_PADDING }}
        >
          {lane.bars.map((bar) => (
            <BarView key={bar.callId} bar={bar} selected={bar.callId === selectedId} onSelect={onSelect} />
          ))}
        </div>
      ))}
      {lanes.length === 0 ? <div className="h-10" /> : null}
    </div>
  );
}
