import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach, vi } from 'vitest';
import '../src/i18n';

// jsdom has neither a canvas nor scrolling and complains about both. The chart then estimates the width of its texts.
vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null);
vi.spyOn(window, 'scrollTo').mockReturnValue(undefined);

afterEach(cleanup);
