import { useTranslation } from 'react-i18next';

const entries = [
  ['board.legend.planned', 'h-3 w-6 bg-ship'],
  ['board.legend.transit', 'h-2 w-6 chart-transit'],
  ['board.legend.proposed', 'h-3 w-6 border-2 border-dashed border-ship-preview'],
  ['board.legend.closed', 'h-3 w-6 chart-closed'],
  ['board.legend.window', 'h-3 w-6 bg-ship-preview'],
] as const;

export function LegendView() {
  const { t } = useTranslation();
  return (
    <ul className="flex flex-wrap gap-x-4 gap-y-1 text-note text-ink-soft">
      {entries.map(([key, swatch]) => (
        <li key={key} className="flex items-center gap-1.5">
          <span aria-hidden="true" className={`inline-block shrink-0 ${swatch}`} />
          {t(key)}
        </li>
      ))}
    </ul>
  );
}
