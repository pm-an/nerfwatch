import type { TFunction } from 'i18next';

export function durationText(minutes: number, t: TFunction): string {
  const hours = Math.floor(minutes / 60);
  const rest = minutes % 60;
  return [hours > 0 ? t('calls.hours', { hours }) : '', rest > 0 ? t('calls.minutes', { minutes: rest }) : ''].filter(Boolean).join(' ');
}
