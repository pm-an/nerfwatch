import { useTranslation } from 'react-i18next';

export function LegendView({ isShipChosen }: { isShipChosen: boolean }) {
  const { t } = useTranslation();
  const entries = [
    { label: t('board.legendStay'), mark: 'h-3 w-6 rounded-r-full bg-ship' },
    { label: t('board.legendPreview'), mark: 'h-3 w-6 rounded-r-full border-2 border-ship-preview' },
    { label: t('board.legendTransit'), mark: 'w-6 border-t-2 border-dashed border-ship' },
    ...(isShipChosen ? [{ label: t('board.legendWater'), mark: 'h-1.5 w-6 bg-water-deep' }] : []),
  ];
  return (
    <ul className="flex flex-wrap gap-x-5 gap-y-1 text-note text-ink-soft">
      {entries.map(({ label, mark }) => (
        <li key={label} className="flex items-center gap-2">
          <span className={mark} />
          {label}
        </li>
      ))}
    </ul>
  );
}
