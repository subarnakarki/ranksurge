import { defineConfig } from 'vitest/config';

export default defineConfig({
  test: {
    include: ['test/**/*.test.ts'],
    // Design targets from the GDD are tracked separately: see test/targets/README.md.
    exclude: ['test/targets/**', 'node_modules/**'],
    testTimeout: 30_000,
  },
});
