import { useTranslation } from 'react-i18next';
import type { Berth } from '../api/client';
import { lanes, type Ship } from './layout';
import { ShipView } from './ShipView';

interface BerthProps {
  berth: Berth;
  ships: Ship[];
  from: number;
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

/** Depth shown by tone, as on a chart: the deeper the water, the darker. */
function tone(depth: number): string {
  if (depth >= 8) {
    return 'bg-water';
  }

  return depth >= 6 ? 'bg-water-shallow' : 'bg-paper';
}

export function BerthView({ berth, ships, from, selectedId, onChoose }: BerthProps) {
  const { t } = useTranslation();
  // One grid in order of time, with the lane as its row, so that a new ship never remounts the others.
  const rows = lanes(
    ships.filter((ship) => ship.berth === berth.code),
    from,
  )
    .flatMap((lane, row) => lane.map((placed) => ({ placed, row: row + 1 })))
    .sort((a, b) => a.placed.ship.arrival - b.placed.ship.arrival);
  return (
    <div className="grid grid-cols-[minmax(0,1fr)] gap-1 border-b border-ink-soft py-2">
      <div className={`sticky left-0 flex w-fit max-w-[75vw] flex-wrap items-baseline gap-x-3 border border-paper-edge px-2 ${tone(berth.depth)}`}>
        <h2 className="font-chart text-lead">{t('board.berth', { code: berth.code })}</h2>
        <span className="text-note">{t('board.berthFacts', { length: berth.length, depth: berth.depth })}</span>
        {berth.hasShorePower ? <span className="text-note">{t('board.power')}</span> : null}
      </div>
      <div className="grid grid-cols-[minmax(0,1fr)] items-end gap-y-1">
        {rows.map(({ placed, row }) => (
          <ShipView key={placed.ship.key} placed={placed} row={row} selected={placed.ship.callId === selectedId} onChoose={onChoose} />
        ))}
      </div>
      {rows.length === 0 ? <p className="sticky left-0 w-fit text-note text-ink-soft">{t('board.quiet')}</p> : null}
    </div>
  );
}
