/** The element that shows a call on the board: its entry in a list or its bar in the chart. */
export function callElementId(callId: string): string {
  return `call-${callId}`;
}

export function focusElement(id: string): void {
  document.getElementById(id)?.focus();
}
