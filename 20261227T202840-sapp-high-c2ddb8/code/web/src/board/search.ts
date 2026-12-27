/** What the address says about the board. */
export interface BoardSearch {
  from?: string;
  call?: string;
}

export const readSearch = ({ from, call }: Record<string, unknown>): BoardSearch => ({
  ...(typeof from === 'string' ? { from } : {}),
  ...(typeof call === 'string' ? { call } : {}),
});
