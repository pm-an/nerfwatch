import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { TideModel } from './chartModel';
import { NotesView } from './NotesView';

export function TideView({ tide }: { tide: TideModel }) {
  const { t } = useTranslation();
  const summaryId = useId();
  return (
    <div className="border-b border-water-deep">
      <svg
        role="img"
        aria-label={t('board.tide')}
        aria-describedby={summaryId}
        viewBox="0 0 1000 100"
        preserveAspectRatio="none"
        className="block h-24 w-full"
      >
        {tide.windows.map((window) => (
          <rect key={window.x} x={window.x} width={window.width} y="0" height="100" className="fill-ship-preview/20" />
        ))}
        <path d={tide.curve} className="fill-water/70 stroke-water-deep" strokeWidth="2" vectorEffect="non-scaling-stroke" />
      </svg>
      <NotesView notes={tide.marks} className="text-ink-soft" />
      <p id={summaryId} className="sticky left-0 w-fit max-w-[18rem] px-2 py-1 text-note">
        {tide.summary}
      </p>
    </div>
  );
}
