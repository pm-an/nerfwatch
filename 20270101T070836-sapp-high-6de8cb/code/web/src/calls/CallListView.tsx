import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { RequestLine } from './RequestLine';

interface CallListViewProps {
  title: string;
  calls: readonly Call[];
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, chosenId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <div className="grid gap-2">
      <h2 id={headingId} className="font-chart text-lead font-semibold">
        {title}
      </h2>
      <ul aria-labelledby={headingId} className="grid gap-2">
        {calls.map((call) => (
          <li key={call.id}>
            <button
              type="button"
              aria-pressed={call.id === chosenId}
              className="grid min-h-11 w-full cursor-pointer gap-0.5 rounded-chart border border-ink-soft bg-paper-raised px-3 py-2 text-left hover:bg-water-shallow aria-pressed:border-l-4 aria-pressed:bg-water-shallow"
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <span className="font-chart font-semibold">{call.vesselName}</span>{' '}
              <span className="text-note font-medium">{t('calls.priority', { priority: call.priority })}</span>{' '}
              <span className="text-note text-ink-soft">
                <RequestLine call={call} />
              </span>
            </button>
          </li>
        ))}
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
      </ul>
    </div>
  );
}
