import type { TFunction } from 'i18next';

const minutesPerHour = 60;

export function formatStay(t: TFunction, stayMinutes: number): string {
  const hours = Math.floor(stayMinutes / minutesPerHour);
  const minutes = stayMinutes % minutesPerHour;
  if (hours === 0) {
    return t('calls.minutes', { minutes });
  }
  return minutes === 0 ? t('calls.hours', { hours }) : t('calls.hoursAndMinutes', { hours, minutes });
}
