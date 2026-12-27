import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { callControlId } from '../shared/focus';
import { formatMoment } from '../time';
import { durationText } from './duration';

interface CallListsViewProps {
  waiting: Call[];
  replan: Call[];
  selectedId: string | undefined;
  onSelect: (callId: string) => void;
}

export function CallListsView({ waiting, replan, selectedId, onSelect }: CallListsViewProps) {
  const { t } = useTranslation();
  const lists = [
    ['calls.waiting', waiting],
    ['calls.replan', replan],
  ] as const;
  return lists.map(([title, calls]) => (
    <div key={title} className="grid grid-cols-[minmax(0,1fr)] gap-2">
      <h2 className="border-b border-ink font-chart text-lead font-semibold">{t(title)}</h2>
      <ul aria-label={t(title)} className="grid grid-cols-[minmax(0,1fr)] gap-2">
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <button
              id={callControlId(call.id)}
              type="button"
              aria-current={call.id === selectedId ? 'true' : undefined}
              onClick={() => { onSelect(call.id); }}
              className="grid w-full cursor-pointer grid-cols-[minmax(0,1fr)] gap-0.5 rounded-chart border border-ink-soft bg-paper-raised px-3 py-2 text-left hover:bg-water-shallow aria-[current]:border-2 aria-[current]:border-ship-preview aria-[current]:bg-water-shallow"
            >
              <span className="font-chart text-lead font-semibold wrap-anywhere">{call.vesselName}</span>
              <span className="font-medium">{t('calls.priority', { priority: call.priority })}</span>
              <span className="text-note wrap-anywhere">
                {t('calls.details', {
                  length: call.length,
                  draught: call.draught,
                  stay: durationText(call.stayMinutes, t),
                  arrival: formatMoment(Date.parse(call.requestedArrival)),
                })}
              </span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  ));
}
