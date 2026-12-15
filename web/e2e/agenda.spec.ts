import { expect, test, type Page } from '@playwright/test'
import { cpf, plate, sessions } from './helpers.ts'

test.use({ storageState: sessions.Atendente })

async function post<T>(page: Page, path: string, body: unknown): Promise<T> {
  const result = await page.evaluate(
    async ({ path, body }) => {
      const { token } = JSON.parse(localStorage.getItem('oficina.session') ?? '{}') as { token: string }
      const response = await fetch(`/api${path}`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
        body: JSON.stringify(body),
      })
      if (!response.ok) throw new Error(`${path} respondeu ${response.status}`)
      return (await response.json()) as unknown
    },
    { path, body },
  )
  return result as T
}

function weekdayAhead(): string {
  const day = new Date()
  day.setUTCDate(day.getUTCDate() + 30 + Math.floor(Math.random() * 300))
  while (day.getUTCDay() === 0 || day.getUTCDay() === 6) day.setUTCDate(day.getUTCDate() + 1)
  return day.toISOString().slice(0, 10)
}

test('a booked car shows up on the agenda and becomes a service order when it arrives', async ({ page }) => {
  await page.goto('/agenda')
  await expect(page.getByRole('heading', { name: 'Agenda' })).toBeVisible()

  const carPlate = plate()
  const customer = await post<{ id: string }>(page, '/customers', {
    name: 'Otávio Nunes',
    cpf: cpf(),
    phone: '19977776666',
    email: null,
  })
  await post(page, '/vehicles', { customerId: customer.id, plate: carPlate, brand: 'Volkswagen', model: 'Polo', year: 2020 })

  await page.getByRole('button', { name: 'Novo agendamento' }).click()
  const dialog = page.getByRole('dialog', { name: 'Novo agendamento' })
  await dialog.getByLabel('Veículo', { exact: true }).fill(carPlate)
  await dialog.getByRole('list', { name: 'Veículos encontrados' }).getByRole('button', { name: new RegExp(carPlate) }).click()
  await dialog.getByLabel('Dia').fill(weekdayAhead())
  await dialog.getByRole('button', { name: /^\d\d:\d\d$/ }).first().click()
  await dialog.getByLabel('Motivo').fill('Barulho no câmbio')
  await dialog.getByRole('button', { name: 'Agendar' }).click()
  await expect(dialog).toBeHidden()

  const row = page.getByRole('listitem').filter({ hasText: carPlate })
  await expect(row).toContainText('Otávio Nunes')
  await expect(row).toContainText('Barulho no câmbio')
  await row.getByRole('button', { name: `Carro chegou: ${carPlate}` }).click()

  await expect(page.getByRole('heading', { level: 1 })).toContainText('Aberta')
  await expect(page.getByText('Barulho no câmbio')).toBeVisible()
})
