import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { Button } from '../shared/Button';
import { formatMoment } from '../shared/time';

interface CallListViewProps {
  title: 'calls.waiting' | 'calls.replan';
  calls: readonly Call[];
  selectedId: string | undefined;
  onChoose: (id: string) => void;
}

export function CallListView({ title, calls, selectedId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <section className="grid gap-2">
      <h2 id={headingId} className="border-b border-paper-edge font-chart text-lead">
        {t(title)}
      </h2>
      <ul aria-labelledby={headingId} className="grid gap-2">
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <Button
              tone="quiet"
              aria-current={call.id === selectedId ? true : undefined}
              className={`grid w-full py-2 text-left ${call.id === selectedId ? 'border-l-4 border-l-ship' : ''}`}
              onClick={() => { onChoose(call.id); }}
            >
              <span>{call.vesselName}</span>
              <span className="flex flex-wrap justify-between gap-x-3 text-note font-normal">
                <span>{t('calls.priority', { priority: call.priority })}</span>
                <span>{t('calls.requested', { arrival: formatMoment(Date.parse(call.requestedArrival)) })}</span>
              </span>
            </Button>
          </li>
        ))}
      </ul>
    </section>
  );
}
