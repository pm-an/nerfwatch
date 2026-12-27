import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { TIDE_BOX, type ChartModel } from './model';
import { NotesView } from './NotesView';

export function TideView({ tide, highWaters }: Pick<ChartModel, 'tide' | 'highWaters'>) {
  const { t } = useTranslation();
  const summaryId = useId();
  return (
    <div className="border-t border-ink pt-2">
      <p id={summaryId} className="sticky left-0 w-fit max-w-72 text-note text-ink-soft">
        {tide.summary}
      </p>
      <NotesView lanes={highWaters} className="text-ink" />
      <svg
        role="img"
        aria-label={t('board.tide')}
        aria-describedby={summaryId}
        viewBox={`0 0 ${TIDE_BOX.width} ${TIDE_BOX.height}`}
        preserveAspectRatio="none"
        className="block h-28 w-full"
      >
        <path d={tide.water} className="fill-water stroke-water-deep" strokeWidth="2" vectorEffect="non-scaling-stroke" />
        {tide.windows.map((window) => (
          <rect
            key={window.start}
            x={window.start * TIDE_BOX.width}
            y={TIDE_BOX.height - 10}
            width={(window.end - window.start) * TIDE_BOX.width}
            height="10"
            className="fill-ship-preview"
          />
        ))}
        {tide.neededLine === null ? null : (
          <line
            x1="0"
            x2={TIDE_BOX.width}
            y1={tide.neededLine}
            y2={tide.neededLine}
            className="stroke-ship-preview"
            strokeWidth="2"
            strokeDasharray="6 4"
            vectorEffect="non-scaling-stroke"
          />
        )}
      </svg>
    </div>
  );
}
