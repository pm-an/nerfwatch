import { useTranslation } from 'react-i18next';
import './chart.css';

const entries = [
  ['bar-body', 'legend.stay'],
  ['bar-transit', 'legend.transit'],
  ['swatch-preview', 'legend.preview'],
  ['closure-band', 'legend.closed'],
  ['window-band border border-water-deep', 'legend.window'],
] as const;

export function LegendView() {
  const { t } = useTranslation();
  return (
    <ul className="flex flex-wrap gap-x-4 gap-y-1 text-note text-ink-soft">
      {entries.map(([swatch, label]) => (
        <li key={label} className="flex items-center gap-1">
          <span className={`inline-block h-3 w-6 ${swatch}`} aria-hidden="true" />
          {t(label)}
        </li>
      ))}
    </ul>
  );
}
