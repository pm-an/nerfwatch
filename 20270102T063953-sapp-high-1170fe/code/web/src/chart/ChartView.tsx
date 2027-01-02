import './chart.css';
import { useTranslation } from 'react-i18next';
import { BarView, LabelView } from './BarView';
import { TideView } from './TideView';
import type { BerthRow, ChartBehavior } from './useChartBehavior';

function RulerView({ ticks }: Pick<ChartBehavior, 'ticks'>) {
  return (
    <div className="relative h-9 border-b border-ink">
      <div className="chart-scale" />
      {ticks.map((tick) => (
        <span key={tick.at} className={`absolute top-3 pl-1 text-note ${tick.isMidnight ? 'font-bold' : ''}`} style={{ left: tick.left }}>
          {tick.label}
        </span>
      ))}
    </div>
  );
}

function CaptionView({ name, details }: { name: string; details: string }) {
  return (
    <p className="chart-caption px-2 py-1 text-note">
      <span className="pr-2 font-chart text-body font-bold">{name}</span>
      <span className="text-ink-soft">{details}</span>
    </p>
  );
}

function WaterView({ chosen, waterBands }: Pick<ChartBehavior, 'chosen' | 'waterBands'>) {
  const { t } = useTranslation();
  return chosen ? (
    <div className="border-t border-paper-edge">
      <CaptionView name={t('board.water')} details={t('board.waterDetails', { vessel: chosen.vesselName, draught: chosen.draught })} />
      <div className="relative mb-2 h-3 bg-paper-edge">
        {waterBands.map((band) => (
          <div key={band.key} className="absolute inset-y-0 bg-water-deep" style={{ left: band.left, width: band.width }} />
        ))}
      </div>
    </div>
  ) : null;
}

function ClosuresView({ closureLanes }: Pick<ChartBehavior, 'closureLanes'>) {
  const { t } = useTranslation();
  return closureLanes.length > 0 ? (
    <div className="border-t border-paper-edge pb-1">
      <CaptionView name={t('board.closures')} details={t('board.closuresDetails')} />
      {closureLanes.map((lane, index) => (
        <div key={index} className="relative" style={{ height: lane.height }}>
          {lane.items.map((placed) => (
            <div key={placed.item.key} className="absolute inset-y-0" style={{ left: placed.outer.left, width: placed.outer.width }}>
              <span className="chart-hull border-2 border-problem bg-problem-soft" style={{ left: placed.stay.left, width: placed.stay.width }} />
              <LabelView placed={placed} lane={lane} />
            </div>
          ))}
        </div>
      ))}
    </div>
  ) : null;
}

function BerthRowView({ row, closureBands, ticks, chosen, onChoose }: { row: BerthRow } & Pick<ChartBehavior, 'closureBands' | 'ticks' | 'chosen' | 'onChoose'>) {
  const { t } = useTranslation();
  const { berth, lanes, tone } = row;
  return (
    <div className="border-t border-ink-soft">
      <CaptionView
        name={t('board.berth', { code: berth.code })}
        details={t(berth.hasShorePower ? 'board.berthWithPower' : 'board.berthDetails', { length: berth.length, depth: berth.depth })}
      />
      <div className="relative min-h-9 py-1" style={{ backgroundImage: tone }}>
        {closureBands.map((band) => (
          <div key={band.key} className="absolute inset-y-0 border-x-2 border-problem bg-problem-soft" style={{ left: band.left, width: band.width }} />
        ))}
        {ticks.map((tick) => (
          <div key={tick.at} className="absolute inset-y-0 w-px bg-paper-raised" style={{ left: tick.left }} />
        ))}
        {lanes.map((lane, index) => (
          <div key={index} className="relative" style={{ height: lane.height }}>
            {lane.items.map((placed) => (
              <BarView key={placed.item.key} placed={placed} lane={lane} isChosen={placed.item.call.id === chosen?.id} onChoose={onChoose} />
            ))}
          </div>
        ))}
      </div>
    </div>
  );
}

export function ChartView({ width, measure, ticks, tide, highWater, descriptionId, closureLanes, closureBands, waterBands, rows, chosen, onChoose }: ChartBehavior) {
  const { t } = useTranslation();
  return (
    <section ref={measure} aria-label={t('board.chart')} tabIndex={0} className="@container overflow-x-auto border-2 border-ink bg-paper-raised">
      <div className="relative" style={{ width }}>
        <RulerView ticks={ticks} />
        <TideView tide={tide} highWater={highWater} width={width} descriptionId={descriptionId} />
        <WaterView chosen={chosen} waterBands={waterBands} />
        <ClosuresView closureLanes={closureLanes} />
        {rows.map((row) => (
          <BerthRowView key={row.berth.code} row={row} closureBands={closureBands} ticks={ticks} chosen={chosen} onChoose={onChoose} />
        ))}
      </div>
    </section>
  );
}
