import { useTranslation } from 'react-i18next';
import { formatMoment, type Period } from '../time';
import { labelWidth, percent, span, type PlacedBar } from './layout';

interface BarViewProps {
  bar: PlacedBar;
  period: Period;
  selected: boolean;
  onChoose: (id: string) => void;
}

const labelStyle = ({ left, right, labelFromLeft }: PlacedBar) =>
  labelFromLeft
    ? { marginLeft: percent(left), maxWidth: `min(${labelWidth}, ${percent(1 - left)})` }
    : { marginLeft: 'auto', marginRight: percent(1 - right), maxWidth: `min(${labelWidth}, ${percent(right)})` };

/** The name of the ship above its stay, with the passages through the channel at both ends. */
export function BarView({ bar, period, selected, onChoose }: BarViewProps) {
  const { t } = useTranslation();
  const planned = bar.kind === 'planned';
  // A very short stay still gets a bar that can be seen and hit, inside the chart.
  const position = { ...span(bar.arrival, bar.departure, period), left: `min(${percent(bar.left)}, 100% - 1.5rem)` };
  return (
    <div className="pointer-events-none col-start-1 row-start-1 flex min-w-0 flex-col justify-end">
      <span
        aria-hidden={planned || undefined}
        // Raised, so that the boxes of other bars in the lane never lie over the name.
        className={`relative z-10 w-max text-note font-medium [overflow-wrap:anywhere] ${planned ? 'text-ink' : 'text-ship-preview'}`}
        style={labelStyle(bar)}
      >
        {bar.name}
      </span>
      <div className="relative h-7">
        <span className="transit" style={span(bar.arrival - bar.transit, bar.arrival, period)} />
        <span className="transit" style={span(bar.departure, bar.departure + bar.transit, period)} />
        {planned ? (
          <button
            type="button"
            aria-label={t('board.stay', { vessel: bar.name, berth: bar.berth, arrival: formatMoment(bar.arrival) })}
            aria-current={selected ? 'true' : undefined}
            className="hull pointer-events-auto cursor-pointer bg-ship hover:bg-water-deep aria-[current=true]:ring-2 aria-[current=true]:ring-ship-preview aria-[current=true]:ring-offset-2"
            style={position}
            onClick={() => {
              onChoose(bar.callId);
            }}
          />
        ) : (
          <span className="hull preview border-2 border-dashed border-ship-preview bg-paper-raised" style={position} />
        )}
      </div>
    </div>
  );
}
