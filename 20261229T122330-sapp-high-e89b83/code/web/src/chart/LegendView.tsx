import { useTranslation } from 'react-i18next';

/** Explains the marks by their shape, not by their colour alone. */
export function LegendView({ hasPassages, isNowInView }: { hasPassages: boolean; isNowInView: boolean }) {
  const { t } = useTranslation();
  return (
    <ul className="flex flex-wrap gap-x-6 gap-y-1 text-note text-ink-soft">
      <li className="flex items-center gap-2">
        <span className="chart-bow relative h-4 w-12 border-2 border-ship bg-paper-raised">
          <span className="absolute inset-y-0 left-1/4 w-1/2 bg-ship" />
        </span>
        {t('board.planned')}
      </li>
      <li className="flex items-center gap-2">
        <span className="chart-bow relative h-4 w-12 border-2 border-dashed border-ship-preview bg-paper-raised">
          <span className="absolute inset-y-0 left-1/4 w-1/2 bg-ship-preview" />
        </span>
        {t('board.preview')}
      </li>
      <li className="flex items-center gap-2">
        <span className="chart-closed h-4 w-6" />
        {t('board.closed')}
      </li>
      {hasPassages ? (
        <li className="flex items-center gap-2">
          <span className="chart-passage w-6 bg-water-deep" />
          {t('board.passage')}
        </li>
      ) : null}
      {isNowInView ? (
        <li className="flex items-center gap-2">
          <span className="h-4 border-l-2 border-focus" />
          {t('board.now')}
        </li>
      ) : null}
    </ul>
  );
}
