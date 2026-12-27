/** What the address of the board remembers. */
export interface BoardSearch {
  /** Start of the visible period, as ISO time. */
  from?: string;
  /** Id of the chosen call. */
  call?: string;
}

/** Reads values as plain text. The router would read an id of digits as a number and put quotes around it. */
export function readSearch(text: string): Record<string, string> {
  return Object.fromEntries(new URLSearchParams(text));
}

export function writeSearch(search: Record<string, unknown>): string {
  const texts = Object.entries(search).filter((entry): entry is [string, string] => typeof entry[1] === 'string');
  return texts.length === 0 ? '' : `?${new URLSearchParams(texts).toString()}`;
}
