import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { formatMetres } from '../shared/formatNumber';
import type { Chart } from './useChartBehavior';

/** What each row of the chart is, in a column that stays in place while the time axis scrolls. */
export function RowLabelsView({ chart, rows }: { chart: Chart; rows: number }) {
  const { t } = useTranslation();
  const deep = (depth: number) => t('board.deep', { value: formatMetres(depth) });
  return (
    <>
      <RowLabelView row={1}>
        <p>{t('board.utc')}</p>
      </RowLabelView>
      <RowLabelView row={2}>{chart.closures.length > 0 ? <p className="py-1 text-problem">{t('board.closed')}</p> : null}</RowLabelView>
      {chart.berths.map(({ berth }, index) => (
        <RowLabelView key={berth.code} row={index + 3}>
          <h3 className="font-chart text-lead leading-tight text-ink">{t('board.berth', { berth: berth.code })}</h3>
          <p>{t('board.long', { value: formatMetres(berth.length) })}</p>
          <p>{deep(berth.depth)}</p>
          {berth.hasShorePower ? <p>{t('board.power')}</p> : null}
        </RowLabelView>
      ))}
      <RowLabelView row={rows - 1}>
        <p className="font-medium text-ink">{t('board.channel')}</p>
        <p>{deep(chart.channelDepth)}</p>
      </RowLabelView>
      <RowLabelView row={rows}>
        <p className="font-medium text-ink">{t('board.tideRow')}</p>
      </RowLabelView>
    </>
  );
}

function RowLabelView({ row, children }: { row: number; children: ReactNode }) {
  return (
    <div className={`col-start-1 grid content-start px-2 text-note wrap-anywhere text-ink-soft ${row > 2 ? 'border-t border-ink py-2' : ''}`} style={{ gridRow: row }}>
      {children}
    </div>
  );
}
