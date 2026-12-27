import type { CSSProperties, ReactNode } from 'react';
import { CHART_HOURS, type Named, type Placed } from './lanes';

interface Hours {
  start: number;
  length?: number;
}

/** Hands a place on the time axis to the style sheet, which knows how wide an hour is. */
export function inHours({ start, length = 0 }: Hours): CSSProperties {
  return { '--start': start, '--length': length } as CSSProperties;
}

interface LanesProps<T> {
  lanes: readonly (readonly Placed<T>[])[];
  render: (placed: Placed<T>) => ReactNode;
}

export function NameView({ item, offset, width }: Placed<Named>) {
  return (
    <span className="chart-name" style={{ ...inHours({ start: offset }), '--width': `${width}rem` } as CSSProperties}>
      {item.text}
    </span>
  );
}

export function LanesView<T extends { key: string }>({ lanes, render }: LanesProps<T>) {
  return lanes.map((lane) => (
    <div key={lane[0]?.item.key} className="chart-lane">
      {lane.map((placed) => (
        <div
          key={placed.item.key}
          className={placed.endsWithChart ? 'chart-place chart-place-end' : 'chart-place'}
          style={inHours({ start: placed.start, length: CHART_HOURS - placed.start })}
        >
          {render(placed)}
        </div>
      ))}
    </div>
  ));
}
