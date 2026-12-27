import type { CSSProperties } from 'react';
import type { Bar } from './chartModel';
import type { Placed } from './lanes';

export const placeOf = (placed: Placed<Bar>): CSSProperties => ({
  gridColumn: `${String(placed.column.from + 1)} / ${String(placed.column.to + 1)}`,
  gridRow: placed.lane + 1,
});

const looks = {
  planned: { frame: 'border-solid border-ship bg-paper-raised', stay: 'bg-ship', transit: 'transit' },
  proposed: { frame: 'border-dashed border-ship-preview bg-paper-raised', stay: 'bg-ship-preview', transit: 'transit-preview' },
  suggested: { frame: 'border-dotted border-ship-preview bg-paper-raised', stay: 'bg-water-shallow', transit: 'transit-preview' },
};

/** The name of the ship with its bar below: transit in, stay at the berth, transit out. */
export function BarView({ placed }: { placed: Placed<Bar> }) {
  const { item } = placed;
  const look = looks[item.kind];
  return (
    <span className="block w-full">
      <span
        className={`block text-note leading-tight font-medium wrap-anywhere ${placed.alignEnd ? 'text-right' : 'text-left'}`}
        style={{ marginLeft: `${String(placed.labelOffset)}%` }}
      >
        {item.label}
      </span>
      <span
        aria-hidden="true"
        className={`mt-0.5 flex h-4 min-w-1 overflow-hidden rounded-chart border-2 ${look.frame} ${item.selected ? 'outline-2 outline-offset-1 outline-focus' : ''}`}
        style={{ marginLeft: `${String(placed.offset)}%`, width: `${String(placed.width)}%` }}
      >
        <span className={look.transit} style={{ width: `${String(item.inbound)}%` }} />
        <span className={`flex-1 ${look.stay}`} />
        <span className={look.transit} style={{ width: `${String(item.outbound)}%` }} />
      </span>
    </span>
  );
}
