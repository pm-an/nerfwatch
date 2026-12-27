import { useTranslation } from 'react-i18next';
import type { PassageModel } from './chartModel';

interface PassageViewProps {
  passage: PassageModel;
}

/** Shows as an open lane when the chosen ship has enough water below it in the channel. */
export function PassageView({ passage }: PassageViewProps) {
  const { t } = useTranslation();
  return (
    <div className="border-t border-ink-soft pb-2">
      <p className="sticky left-0 w-fit max-w-72 px-2 py-1 text-note font-bold text-ship-preview wrap-anywhere sm:max-w-xl">
        {t(passage.windows.length > 0 ? 'board.passage' : 'board.noPassage', { vessel: passage.vessel })}
      </p>
      <div className="relative h-3 border-y border-ship-preview" aria-hidden="true">
        {passage.windows.map((window) => (
          <span key={window.left} className="absolute inset-y-0 bg-ship-preview" style={{ left: `${window.left}%`, width: `${window.width}%` }} />
        ))}
      </div>
    </div>
  );
}
