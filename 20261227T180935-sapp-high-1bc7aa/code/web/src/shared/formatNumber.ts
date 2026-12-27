const metres = new Intl.NumberFormat('en-GB', { maximumFractionDigits: 2, useGrouping: false });

export function formatMetres(value: number): string {
  return metres.format(value);
}
