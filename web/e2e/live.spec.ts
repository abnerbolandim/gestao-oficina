import { expect, test } from '@playwright/test'
import { cpf, sessions } from './helpers.ts'

test('the mechanic sees a new customer appear without reloading the page', async ({ browser }) => {
  const customerCpf = cpf()
  const shownCpf = customerCpf.replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, '$1.$2.$3-$4')
  const desk = await browser.newContext({ storageState: sessions.Atendente })
  const mechanic = await browser.newContext({ storageState: sessions.Mecânico })
  const deskPage = await desk.newPage()
  const mechanicPage = await mechanic.newPage()

  await mechanicPage.goto('/clientes')
  await expect(mechanicPage.getByText('Ao vivo', { exact: true })).toBeVisible()
  await mechanicPage.getByRole('searchbox', { name: 'Buscar clientes' }).fill(customerCpf)
  await expect(mechanicPage.getByText(/Nenhum cliente encontrado/)).toBeVisible()

  await deskPage.goto('/clientes')
  await deskPage.getByRole('button', { name: 'Novo cliente' }).click()
  const form = deskPage.getByRole('dialog', { name: 'Novo cliente' })
  await form.getByLabel('Nome completo').fill('Cliente Ao Vivo')
  await form.getByLabel('CPF').fill(customerCpf)
  await form.getByLabel('Telefone').fill('19988887777')
  await form.getByRole('button', { name: 'Cadastrar cliente' }).click()
  await expect(form).toBeHidden()

  await expect(mechanicPage.getByRole('cell', { name: shownCpf })).toBeVisible({ timeout: 5_000 })

  await desk.close()
  await mechanic.close()
})
