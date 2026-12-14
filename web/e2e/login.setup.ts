import { expect, test as setup } from '@playwright/test'
import { sessions } from './helpers.ts'

for (const [role, file] of Object.entries(sessions)) {
  setup(`sign in as ${role}`, async ({ page }) => {
    await page.goto('/login')
    await page.getByRole('button', { name: role }).click()
    await page.getByRole('button', { name: 'Entrar' }).click()
    await expect(page.getByRole('heading', { name: 'Resumo' })).toBeVisible()
    await page.context().storageState({ path: file })
  })
}
