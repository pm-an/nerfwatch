import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { formatDuration, formatTime } from '../shared/time';

/** What the ship asked for. */
export function RequestLine({ call }: { call: Call }) {
  const { t } = useTranslation();
  return t('calls.asks', {
    arrival: formatTime(Date.parse(call.requestedArrival)),
    duration: formatDuration(call.stayMinutes),
  });
}
