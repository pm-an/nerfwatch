/** A stay in minutes as hours and two-digit minutes. */
export function hoursAndMinutes(stayMinutes: number) {
  return { hours: Math.floor(stayMinutes / 60), minutes: String(stayMinutes % 60).padStart(2, '0') };
}
