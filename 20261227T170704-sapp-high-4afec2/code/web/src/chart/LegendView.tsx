import { useId } from 'react';
import { useTranslation } from 'react-i18next';

interface LegendViewProps {
  hasClosures: boolean;
  hasShallow: boolean;
}

export function LegendView({ hasClosures, hasShallow }: LegendViewProps) {
  const { t } = useTranslation();
  const id = useId();
  const entries = [
    { sample: 'sample-water', text: t('legend.water') },
    { sample: 'sample-planned', text: t('legend.stay') },
    { sample: 'sample-proposed', text: t('legend.proposed') },
    ...(hasClosures ? [{ sample: 'sample-closed', text: t('legend.closed') }] : []),
    ...(hasShallow ? [{ sample: 'sample-shallow', text: t('legend.shallow') }] : []),
  ];
  return (
    <div>
      <h3 id={id} className="sr-only">{t('legend.title')}</h3>
      <ul aria-labelledby={id} className="flex flex-wrap gap-x-5 gap-y-1 text-note text-ink-soft">
        {entries.map(({ sample, text }) => (
          <li key={sample} className="flex items-center gap-2">
            <span className={`sample ${sample}`} />
            {text}
          </li>
        ))}
      </ul>
    </div>
  );
}
