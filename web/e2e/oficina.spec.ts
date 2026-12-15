import { expect, test } from '@playwright/test'
import { cpf, mailUrl, plate, sessions } from './helpers.ts'

test.use({ storageState: sessions.Atendente })

test('opens on the dashboard', async ({ page }) => {
  await page.goto('/')

  await expect(page.getByRole('heading', { name: 'Resumo' })).toBeVisible()

  await expect(page.getByRole('region', { name: 'Números do mês' })).toContainText('Faturamento do mês')
  await expect(page.getByRole('table', { name: 'Faturamento por semana' })).toBeAttached()
})

test('the mechanic cannot register customers', async ({ browser }) => {
  const context = await browser.newContext({ storageState: sessions.Mecânico })
  const page = await context.newPage()
  await page.goto('/clientes')

  await expect(page.getByRole('heading', { name: 'Clientes' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Novo cliente' })).toHaveCount(0)
  await context.close()
})

test('a car goes from the front desk to the receipt in the customer inbox', async ({ page, browser, request }) => {
  const customerCpf = cpf()
  const shownCpf = customerCpf.replace(/(\d{3})(\d{3})(\d{3})(\d{2})/, '$1.$2.$3-$4')
  const carPlate = plate()
  const email = `renata.${Date.now()}@exemplo.com`
  const sku = `PFC-${Date.now().toString().slice(-6)}`

  await page.goto('/')
  await page.getByRole('link', { name: 'Clientes' }).click()
  await page.getByRole('button', { name: 'Novo cliente' }).click()
  const customer = page.getByRole('dialog', { name: 'Novo cliente' })
  await customer.getByLabel('Nome completo').fill('Renata Dias')
  await customer.getByLabel('CPF').fill(customerCpf)
  await customer.getByLabel('Telefone').fill('19988887777')
  await customer.getByLabel('E-mail').fill(email)
  await customer.getByRole('button', { name: 'Cadastrar cliente' }).click()
  await expect(customer).toBeHidden()

  await page.getByRole('link', { name: 'Veículos' }).click()
  await page.getByRole('button', { name: 'Novo veículo' }).click()
  const vehicle = page.getByRole('dialog', { name: 'Novo veículo' })
  await vehicle.getByLabel('Dono').fill(customerCpf)
  await vehicle.getByRole('list', { name: 'Clientes encontrados' }).getByRole('button', { name: shownCpf }).click()
  await vehicle.getByLabel('Placa').fill(carPlate)
  await vehicle.getByLabel('Ano').fill('2019')
  await vehicle.getByLabel('Marca').fill('Chevrolet')
  await vehicle.getByLabel('Modelo').fill('Onix')
  await vehicle.getByRole('button', { name: 'Cadastrar veículo' }).click()
  await expect(vehicle).toBeHidden()

  await page.getByRole('link', { name: 'Peças' }).click()
  await page.getByRole('button', { name: 'Nova peça' }).click()
  const newPart = page.getByRole('dialog', { name: 'Nova peça' })
  await newPart.getByLabel('Nome da peça').fill('Pastilha de freio cerâmica')
  await newPart.getByLabel('Código').fill(sku)
  await newPart.getByLabel('Preço (R$)').fill('189.90')
  await newPart.getByLabel('Estoque inicial').fill('4')
  await newPart.getByRole('button', { name: 'Cadastrar peça' }).click()
  await expect(newPart).toBeHidden()

  await page.getByRole('link', { name: 'Ordens de serviço' }).click()
  await page.getByRole('button', { name: 'Nova OS' }).click()
  const opening = page.getByRole('dialog', { name: 'Nova ordem de serviço' })
  await opening.getByLabel('Veículo', { exact: true }).fill(carPlate)
  await opening.getByRole('list', { name: 'Veículos encontrados' }).getByRole('button', { name: new RegExp(carPlate) }).click()
  await opening.getByLabel('O que o cliente relatou').fill('Barulho na roda dianteira ao frear')
  await opening.getByRole('button', { name: 'Abrir ordem de serviço' }).click()

  await expect(page.getByRole('heading', { level: 1 })).toContainText('Aberta')
  const number = (await page.getByRole('heading', { level: 1 }).textContent())?.match(/#(\d+)/)?.[1]
  expect(number).toBeTruthy()
  const orderUrl = page.url()

  const mechanic = await browser.newContext({ storageState: sessions.Mecânico })
  const workshop = await mechanic.newPage()
  await workshop.goto(orderUrl)
  const heading = workshop.getByRole('heading', { level: 1 })

  await workshop.getByRole('button', { name: 'Iniciar serviço' }).click()
  await expect(heading).toContainText('Em andamento')

  const service = workshop.getByRole('form', { name: 'Lançar serviço' })
  await service.getByLabel('Serviço').fill('Troca das pastilhas de freio')
  await service.getByLabel('Valor (R$)').fill('140')
  await service.getByRole('button', { name: 'Lançar serviço' }).click()
  await expect(workshop.getByRole('cell', { name: 'Troca das pastilhas de freio', exact: true })).toBeVisible()

  const part = workshop.getByRole('form', { name: 'Usar peça' })
  await part.getByLabel('Peça', { exact: true }).fill(sku)
  await part.getByRole('list', { name: 'Peças encontradas' }).getByRole('button', { name: sku }).click()
  await part.getByLabel('Quantidade').fill('1')
  await part.getByRole('button', { name: 'Usar peça' }).click()
  await expect(workshop.getByRole('cell', { name: 'Pastilha de freio cerâmica', exact: true })).toBeVisible()

  await workshop.getByRole('button', { name: 'Concluir OS' }).click()
  await workshop.getByRole('button', { name: 'Sim' }).click()
  await expect(heading).toContainText('Concluída')

  await workshop.getByRole('link', { name: 'Ver histórico do carro' }).click()
  await expect(workshop.getByRole('heading', { level: 1 })).toContainText(carPlate)
  const visits = workshop.getByRole('region', { name: 'Resumo do veículo' })
  await expect(visits.getByText('1', { exact: true })).toBeVisible()
  await expect(workshop.getByRole('link', { name: `OS #${number}` })).toBeVisible()

  await expect
    .poll(
      async () => {
        const response = await request.get(`${mailUrl}/api/v1/search`, { params: { query: `to:${email}` } })
        const body = (await response.json()) as { messages: { Subject: string }[] }
        return body.messages.map((m) => m.Subject)
      },
      { timeout: 30_000 },
    )
    .toContain(`Seu carro está pronto! Recibo da OS #${number}`)

  await mechanic.close()
})
