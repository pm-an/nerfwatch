import { percent, type LaneItem, type Placed } from './lanes';

/** The text of a bar or closure, inside it or beside it. Beside it, it gets its own paper so that no line runs through it. */
export function ChartLabel({ placed: { item, label, lane }, className }: { placed: Placed<LaneItem>; className: string }) {
  const isInside = label.place === 'inside';
  return (
    <span
      className={`pointer-events-none absolute flex items-center text-note leading-tight font-medium ${{ inside: 'justify-center text-center', left: 'justify-end text-right', right: '' }[label.place]} ${className}`}
      style={{
        [label.place === 'left' ? 'right' : 'left']: percent(label.offset),
        width: isInside ? percent(label.width) : `${label.width}rem`,
        top: `${lane.top}rem`,
        height: `${lane.height}rem`,
      }}
    >
      <span className={`px-1 [overflow-wrap:anywhere] ${isInside ? '' : 'rounded-chart bg-paper-raised'}`}>{item.text}</span>
    </span>
  );
}
