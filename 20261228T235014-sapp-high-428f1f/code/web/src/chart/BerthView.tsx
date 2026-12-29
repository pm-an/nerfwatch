import { useTranslation } from 'react-i18next';
import type { Berth } from '../api/schema';
import { formatTime } from '../time/time';
import type { ChartStay, PlacedStay } from './layout';

interface BerthViewProps {
  berth: Berth;
  lanes: PlacedStay[][];
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

/** The chosen ship can be there twice: where it is planned, and where it could go. */
function keyOf(stay: ChartStay | undefined): string {
  return stay ? `${stay.callId} ${stay.isProposed ? 'proposed' : 'planned'}` : '';
}

const boxClass = 'chart-ship block shrink-0 text-left';

export function BerthView({ berth, lanes, chosenId, onChoose }: BerthViewProps) {
  const { t } = useTranslation();
  const nameOf = (stay: ChartStay) => t('board.stay', { vessel: stay.vesselName, berth: stay.berth, arrival: formatTime(stay.arrival) });
  return (
    <div className="min-h-28 border-b border-ink-soft pb-2 last:border-b-0">
      <p className="sticky left-0 mb-1 w-fit bg-paper-raised px-3 py-0.5">
        <span className="font-chart text-lead font-semibold">{t('board.berth', { code: berth.code })}</span>{' '}
        <span>{t(berth.hasShorePower ? 'board.berthWithPower' : 'board.berthSize', { length: berth.length, depth: berth.depth })}</span>
      </p>
      {lanes.map((lane) => (
        <div key={keyOf(lane[0]?.stay)} className="flex items-start pt-1">
          {lane.map((placed) =>
            placed.stay.isProposed ? (
              <div key={keyOf(placed.stay)} className={boxClass} style={{ width: placed.box.width, marginLeft: placed.gapBefore }}>
                <ShipView placed={placed} />
              </div>
            ) : (
              <button
                key={keyOf(placed.stay)}
                type="button"
                aria-label={nameOf(placed.stay)}
                aria-pressed={placed.stay.callId === chosenId}
                onClick={() => {
                  onChoose(placed.stay.callId);
                }}
                className={`${boxClass} cursor-pointer aria-pressed:underline focus-visible:-outline-offset-2`}
                style={{ width: placed.box.width, marginLeft: placed.gapBefore }}
              >
                <ShipView placed={placed} />
              </button>
            ),
          )}
        </div>
      ))}
    </div>
  );
}

function ShipView({ placed }: { placed: PlacedStay }) {
  const tone = placed.stay.isProposed ? '-proposed' : '';
  return (
    <>
      <span className="relative block h-5">
        {placed.transits.map((transit) =>
          transit.width > 0 ? <span key={transit.left} className={`chart-transit${tone} absolute inset-y-1.5 block`} style={transit} /> : null,
        )}
        {placed.hull.width > 0 ? <span className={`chart-hull${tone} absolute inset-y-0 block`} style={placed.hull} /> : null}
      </span>
      <span className="block w-fit bg-paper-raised px-0.5 wrap-anywhere">{placed.stay.vesselName}</span>
    </>
  );
}
