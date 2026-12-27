import { useTranslation } from 'react-i18next';
import { CHART_HOURS, type Placed } from './lanes';
import { inHours, LanesView, NameView } from './LanesView';
import type { Bar, BerthRow, Chart } from './model';

interface BerthRowProps {
  row: BerthRow;
  closed: Chart['closed'];
  choose: (callId: string) => void;
}

const percent = (hour: number) => `${(hour / CHART_HOURS) * 100}%`;

/** Deeper water has a darker tone, as on a chart. Where the tide is unknown there is only paper. */
function waterTones(tones: BerthRow['tones']): string {
  const first = tones[0];
  const last = tones.at(-1);
  if (!first || !last) {
    return 'none';
  }
  const stops = tones.map(
    ({ hour, tone }) => `color-mix(in srgb, var(--color-water) ${Math.round(tone * 100)}%, var(--color-water-shallow)) ${percent(hour)}`,
  );
  return `linear-gradient(to right, transparent ${percent(first.hour)}, ${stops.join(', ')}, transparent ${percent(last.hour)})`;
}

export function BerthRowView({ row: { berth, lanes, tones }, closed, choose }: BerthRowProps) {
  const { t } = useTranslation();
  const facts = t('board.berthFacts', { length: berth.length, depth: berth.depth });
  return (
    <div className="chart-berth">
      <p className="chart-berth-title">
        <span className="font-chart text-lead">{t('board.berth', { berth: berth.code })}</span>
        <span className="text-note">{berth.hasShorePower ? `${facts}, ${t('board.shorePower')}` : facts}</span>
      </p>
      <div className="chart-water" style={{ backgroundImage: waterTones(tones) }}>
        {closed.map(({ key, from, to }) => (
          <span key={key} className="chart-closed" style={inHours({ start: from, length: to - from })} />
        ))}
        <LanesView
          lanes={lanes}
          render={(placed) =>
            placed.item.proposed ? (
              <div className="chart-bar chart-bar-proposed">
                <BarView {...placed} />
              </div>
            ) : (
              <button
                type="button"
                className="chart-bar"
                aria-label={t('board.stay', { vessel: placed.item.text, berth: placed.item.berth, arrival: placed.item.arrival })}
                aria-current={placed.item.chosen}
                onClick={() => { choose(placed.item.callId); }}
              >
                <BarView {...placed} />
              </button>
            )
          }
        />
      </div>
    </div>
  );
}

function BarView(placed: Placed<Bar>) {
  const { item, offset } = placed;
  return (
    <>
      <span className="chart-hull" style={inHours({ start: offset })}>
        <span className="chart-transit" style={inHours({ start: 0, length: item.inbound })} />
        <span className="chart-stay" style={inHours({ start: 0, length: item.stay })} />
        <span className="chart-transit" style={inHours({ start: 0, length: item.outbound })} />
      </span>
      <NameView {...placed} />
    </>
  );
}
