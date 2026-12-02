import { test, expect } from '@playwright/test'

const base = process.env.WEB_BASE || 'http://localhost:3020'

test.describe('critical flows smoke', () => {
  test('login page renders', async ({ page }) => {
    await page.goto(`${base}/login`)
    await expect(page.getByRole('button', { name: /войти/i })).toBeVisible()
  })

  test('specialist can open my day after login', async ({ page }) => {
    await page.goto(`${base}/login`)
    await page.getByLabel(/логин/i).fill('demo.user04')
    await page.locator('input[type="password"]').fill('Demo123!')
    await page.getByRole('button', { name: /войти/i }).click()
    await page.waitForURL(/specialist|head|pm|admin/)
    await expect(page.locator('body')).toContainText(/Менеджер задач|Мой день|Очередь/i)
  })
})
