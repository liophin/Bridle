/// <reference types="vitest/config" />
import path from 'node:path';
import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig, loadEnv } from 'vite';

const root = import.meta.dirname;

export default defineConfig(({ mode }) => {
  // The repository root first, then this app's own directory, so its .env wins.
  const env = { ...loadEnv(mode, path.resolve(root, '../..'), ''), ...loadEnv(mode, root, '') };
  const apiOrigin = env.API_ORIGIN || 'http://localhost:5080';

  return {
    plugins: [react(), tailwindcss()],
    resolve: { alias: { '@': path.resolve(root, 'src') } },
    server: {
      port: 5173,
      strictPort: true,
      // Requests use relative /api paths: this proxy forwards them in development and nginx does in the
      // container, so the browser never makes a cross-origin call and no CORS policy is needed.
      proxy: { '/api': { target: apiOrigin, changeOrigin: true } },
    },
    test: {
      environment: 'jsdom',
      globals: true,
      setupFiles: ['./src/test/setup.ts'],
      exclude: ['e2e/**', 'node_modules/**'],
    },
  };
});
