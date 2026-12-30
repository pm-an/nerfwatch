import { useTranslation } from 'react-i18next';
import type { BerthRow } from './useChartBehavior';

const DEEP = 8;
const SHALLOW = 5.5;

function depthTone(depth: number): string {
  if (depth >= DEEP) {
    return 'border-l-water-deep';
  }
  return depth > SHALLOW ? 'border-l-water' : 'border-l-water-shallow';
}

export function BerthLabelView({ row }: { row: BerthRow }) {
  const { t } = useTranslation();
  const { berth, height } = row;
  return (
    <div className={`chart-name ${depthTone(berth.depth)}`} style={{ height: `${height}rem` }}>
      <span className="chart-code">{t('chart.berth', { berth: berth.code })}</span>
      <span>{t('chart.length', { length: berth.length })}</span>
      <span>{t('chart.depth', { depth: berth.depth })}</span>
      {berth.hasShorePower ? <span>{t('chart.power')}</span> : null}
    </div>
  );
}
