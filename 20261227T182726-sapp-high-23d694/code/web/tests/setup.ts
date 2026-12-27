import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach, vi } from 'vitest';
import '../src/i18n';

// jsdom has no layout, so it cannot scroll and says so whenever the router tries.
Object.defineProperty(window, 'scrollTo', { value: () => undefined });

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});
