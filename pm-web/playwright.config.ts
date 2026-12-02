import { defineConfig } from '@playwright/test'

export default defineConfig({
  testDir: './e2e',
  timeout: 60_000,
  use: {
    baseURL: process.env.WEB_BASE || 'http://localhost:3020',
    headless: true,
  },
})
