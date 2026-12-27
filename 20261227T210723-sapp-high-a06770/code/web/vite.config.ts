import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: { port: 5180, host: '127.0.0.1', proxy: { '/api': 'http://127.0.0.1:4100' } },
  test: { environment: 'jsdom', setupFiles: './tests/setup.ts', include: ['src/**/*.test.{ts,tsx}', 'tests/**/*.test.{ts,tsx}'] },
});
