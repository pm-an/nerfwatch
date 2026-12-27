import { callControlId } from '../shared/focus';
import type { Bar } from './model';
import { inRow, over } from './position';

interface LaneViewProps {
  bars: Bar[];
  onSelect: (callId: string) => void;
}

const previews = {
  proposed: 'border-2 border-dashed border-ship-preview bg-paper-raised chart-hatched',
  suggested: 'border-2 border-dashed border-ship-preview bg-water-shallow',
};

export function LaneView({ bars, onSelect }: LaneViewProps) {
  return (
    <div className="chart-enter">
      <div className="grid items-end">
        {bars.map((bar) => {
          const text = `col-start-1 row-start-1 min-w-0 text-note leading-tight font-semibold wrap-anywhere ${bar.alignRight ? 'text-right' : ''}`;
          return bar.kind === 'planned' ? (
            <label key={bar.key} htmlFor={callControlId(bar.callId)} className={`${text} cursor-pointer`} style={inRow(bar.span)}>
              {bar.text}
            </label>
          ) : (
            <span key={bar.key} className={`${text} text-ship-preview`} style={inRow(bar.span)}>
              {bar.text}
            </span>
          );
        })}
      </div>
      <div className="relative mt-0.5 h-6">
        {bars.flatMap((bar) => bar.transits.map((transit, index) => (
          <span key={`${bar.key}-${String(index)}`} aria-hidden="true" className="chart-transit absolute top-2 h-2" style={over(transit)} />
        )))}
        {bars.map((bar) =>
          bar.kind === 'planned' ? (
            <button
              key={bar.key}
              id={callControlId(bar.callId)}
              type="button"
              aria-label={bar.name}
              aria-current={bar.selected ? 'true' : undefined}
              onClick={() => { onSelect(bar.callId); }}
              className={`absolute top-0 h-6 cursor-pointer rounded-chart bg-ship hover:bg-water-deep ${bar.selected ? 'ring-2 ring-ship-preview ring-offset-2' : ''}`}
              style={over(bar.mark)}
            />
          ) : (
            <span key={bar.key} aria-hidden="true" className={`absolute top-0 h-6 rounded-chart ${previews[bar.kind]}`} style={over(bar.mark)} />
          ),
        )}
      </div>
    </div>
  );
}
