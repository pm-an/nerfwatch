import { useTranslation } from 'react-i18next';
import './legend.css';

const entries = ['stay', 'proposed', 'water', 'window', 'closed'] as const;

export function LegendView() {
  const { t } = useTranslation();
  return (
    <ul className="legend" aria-label={t('legend.title')}>
      {entries.map((entry) => (
        <li key={entry} className="flex items-center gap-2">
          <span className={`legend-sign legend-${entry}`} />
          {t(`legend.${entry}`)}
        </li>
      ))}
    </ul>
  );
}
