export const chartId = 'harbour-chart';
export const planDayId = 'plan-the-day';

/** The id of whatever chooses a call: its entry in a list, or its bar in the chart. */
export const callControlId = (callId: string): string => `call-${callId}`;

/** As a ref: moves focus to a panel's heading when it opens, so that keyboard users follow. */
export const focusOnMount = (element: HTMLElement | null): void => {
  element?.focus();
};

/** Focuses the first of these that is on the page and takes focus, so that it is never lost. */
export function focusFirst(...ids: string[]): void {
  for (const id of ids) {
    const element = document.getElementById(id);
    element?.focus();
    if (element && document.activeElement === element) {
      return;
    }
  }
}
