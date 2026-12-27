import '@testing-library/jest-dom/vitest';
import '../src/i18n';
import { cleanup } from '@testing-library/react';
import { afterEach, vi } from 'vitest';

// jsdom has no canvas. Without one the chart estimates how wide a name is.
vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null);
vi.spyOn(window, 'scrollTo').mockReturnValue();

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});
