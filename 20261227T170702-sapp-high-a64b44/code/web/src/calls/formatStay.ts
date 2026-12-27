import type { TFunction } from 'i18next';

/** `3 h`, `45 min` or `2 h 30 min` */
export function formatStay(t: TFunction, stayMinutes: number) {
  const [hours, minutes] = [Math.floor(stayMinutes / 60), stayMinutes % 60];
  if (hours === 0) {
    return t('calls.minutes', { minutes });
  }
  return minutes === 0 ? t('calls.hours', { hours }) : t('calls.hoursAndMinutes', { hours, minutes });
}
