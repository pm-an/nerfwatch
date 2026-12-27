import { useTranslation } from 'react-i18next';

interface LegendViewProps {
  hasChosenShip: boolean;
}

const always = [
  { key: 'stay', swatch: 'ship-hull ship-bow h-3.5' },
  { key: 'transit', swatch: 'ship-transit h-2.5' },
  { key: 'preview', swatch: 'ship-hull ship-bow h-3.5' },
  { key: 'closed', swatch: 'chart-closed h-3.5' },
  { key: 'water', swatch: 'h-3.5 bg-linear-to-r from-water-shallow to-water' },
];

const withChosenShip = [
  { key: 'passable', swatch: 'h-3.5 bg-water-deep' },
  { key: 'needed', swatch: 'border-t-2 border-dashed border-ship-preview' },
];

export function LegendView({ hasChosenShip }: LegendViewProps) {
  const { t } = useTranslation();
  return (
    <ul className="flex flex-wrap gap-x-5 gap-y-1 text-note text-ink-soft">
      {[...always, ...(hasChosenShip ? withChosenShip : [])].map(({ key, swatch }) => (
        <li key={key} className={`flex items-center gap-2 ${key === 'preview' ? 'ship-preview' : ''}`}>
          <span className={`w-8 ${swatch}`} />
          {t(`board.legend.${key}`)}
        </li>
      ))}
    </ul>
  );
}
