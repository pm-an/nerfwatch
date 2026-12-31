import { useTranslation } from 'react-i18next';

interface ChartKeyProps {
  hasClosures: boolean;
  hasWindows: boolean;
}

export function ChartKeyView({ hasClosures, hasWindows }: ChartKeyProps) {
  const { t } = useTranslation();
  const entries = [
    { text: 'planned', sample: 'hull bg-ship' },
    { text: 'preview', sample: 'border-2 border-ship-preview bg-paper-raised' },
    { text: 'water', sample: 'border border-ink-soft bg-linear-to-r from-paper-raised to-water' },
    ...(hasClosures ? [{ text: 'closed', sample: 'closed-water border border-dashed border-problem' }] : []),
    ...(hasWindows ? [{ text: 'moves', sample: 'h-2 border-x-2 border-ink bg-ship-preview' }] : []),
  ];
  return (
    <ul aria-label={t('board.legend.title')} className="flex flex-wrap gap-x-6 gap-y-2 text-note">
      {entries.map(({ text, sample }) => (
        <li key={text} className="flex items-center gap-2">
          <span aria-hidden className={`inline-block w-8 ${sample.startsWith('h-') ? '' : 'h-4'} ${sample}`} />
          {t(`board.legend.${text}`)}
        </li>
      ))}
    </ul>
  );
}
