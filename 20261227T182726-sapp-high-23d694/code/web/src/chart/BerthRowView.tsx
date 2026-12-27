import { useTranslation } from 'react-i18next';
import type { ChartRow, Tone } from './chartModel';
import { ChartHeadingView } from './ChartHeadingView';
import { lanesHeight, ShipView } from './ShipView';

interface BerthRowViewProps {
  row: ChartRow;
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

/** Deeper water is darker, and there is none where the tide is not known. */
function paintWater(tones: readonly Tone[]): string | undefined {
  const [first, last] = [tones[0], tones.at(-1)];
  if (first === undefined || last === undefined || first === last) {
    return undefined;
  }
  const stops = tones.map(
    ({ left, depth }) => `color-mix(in oklab, var(--color-water) ${Math.round(depth * 100)}%, var(--color-water-shallow)) ${left}%`,
  );
  return `linear-gradient(90deg, ${[`transparent ${first.left}%`, ...stops, `transparent ${last.left}%`].join(', ')})`;
}

export function BerthRowView({ row, chosenId, onChoose }: BerthRowViewProps) {
  const { t } = useTranslation();
  const { code, length, depth, hasShorePower } = row.berth;
  return (
    <li className="border-t border-ink-soft">
      <ChartHeadingView title={t('board.berth', { berth: code })}>
        <p className="text-note">{t(hasShorePower ? 'board.berthFactsPower' : 'board.berthFacts', { length, depth })}</p>
      </ChartHeadingView>
      <div className="relative" style={{ height: lanesHeight(row.laneCount) }}>
        <div className="absolute inset-0 -z-20" style={{ backgroundImage: paintWater(row.tones) }} />
        {row.bars.map((bar) => (
          <ShipView key={`${bar.call.id}-${bar.isProposed ? 'proposed' : 'planned'}`} bar={bar} isChosen={bar.call.id === chosenId} onChoose={onChoose} />
        ))}
      </div>
    </li>
  );
}
