import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { Part, ServiceOrder, Vehicle } from '../api/types'
import { fakeApi, renderApp, signIn, type FakeRequest } from '../test/renderApp'

const vehicle: Vehicle = {
  id: 'v1',
  customerId: 'c1',
  customerName: 'Paula Andrade',
  plate: 'ABC1D23',
  brand: 'Fiat',
  model: 'Uno',
  year: 2012,
  createdAt: '2026-12-01T10:00:00Z',
}

const oil: Part = { id: 'p1', name: 'Óleo 5W30 1L', sku: 'OL-5W30', price: 42.9, stock: 10 }

const open: ServiceOrder = {
  id: 'o1',
  number: 11,
  vehicleId: 'v1',
  complaint: 'Troca de óleo',
  status: 'Open',
  services: [],
  parts: [],
  total: 0,
  createdAt: '2026-12-13T15:00:00Z',
  startedAt: null,
  finishedAt: null,
}

function shop(initial: ServiceOrder) {
  let current = initial
  const trail = [{ at: initial.createdAt, userName: 'Ana Atendente', description: 'Abriu a OS' }]
  const calls = fakeApi((request: FakeRequest) => {
    const { method, path, body } = request
    if (path.startsWith('/vehicles/')) return { status: 200, body: vehicle }
    if (path.startsWith('/parts')) return { status: 200, body: { items: [oil], page: 1, pageSize: 20, total: 1 } }
    if (path.endsWith('/activity')) return { status: 200, body: trail }
    if (method === 'GET') return { status: 200, body: current }
    if (path.endsWith('/start')) {
      current = { ...current, status: 'InProgress', startedAt: '2026-12-13T15:10:00Z' }
      trail.push({ at: '2026-12-13T15:10:00Z', userName: 'Marcos Mecânico', description: 'Começou o serviço' })
    }
    if (path.endsWith('/complete')) current = { ...current, status: 'Done', finishedAt: '2026-12-13T16:00:00Z' }
    if (path.endsWith('/services')) {
      const { description, price } = body as { description: string; price: number }
      current = { ...current, services: [{ id: 's1', description, price }], total: current.total + price }
    }
    if (path.endsWith('/parts') && method === 'POST') {
      const { quantity } = body as { quantity: number }
      const subtotal = quantity * oil.price
      current = {
        ...current,
        parts: [{ id: 'i1', partId: oil.id, partName: oil.name, quantity, unitPrice: oil.price, subtotal }],
        total: current.total + subtotal,
      }
    }
    return { status: 200, body: current }
  })
  return calls
}

describe('order page', () => {
  it('shows the car, the owner and what the customer reported', async () => {
    signIn('atendente')
    shop(open)
    renderApp('/ordens/o1')

    expect(await screen.findByRole('heading', { name: /OS #11/ })).toHaveTextContent('Aberta')
    expect(await screen.findByText('Paula Andrade')).toBeInTheDocument()
    expect(screen.getByText('Troca de óleo')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Cancelar OS' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Iniciar serviço' })).not.toBeInTheDocument()
    expect(screen.queryByRole('form', { name: 'Lançar serviço' })).not.toBeInTheDocument()
    const history = screen.getByRole('region', { name: 'Histórico' })
    expect(await within(history).findByText(/Abriu a OS/)).toHaveTextContent('Ana Atendente · Abriu a OS')
  })

  it('lets the mechanic start, add work and parts, and complete after confirming', async () => {
    signIn('mecanico')
    const calls = shop(open)
    const { user } = renderApp('/ordens/o1')

    await user.click(await screen.findByRole('button', { name: 'Iniciar serviço' }))
    expect(await screen.findByRole('heading', { name: /OS #11/ })).toHaveTextContent('Em andamento')
    const history = screen.getByRole('region', { name: 'Histórico' })
    expect(await within(history).findByText(/Começou o serviço/)).toHaveTextContent('Marcos Mecânico · Começou o serviço')

    const serviceForm = screen.getByRole('form', { name: 'Lançar serviço' })
    await user.type(within(serviceForm).getByLabelText('Serviço'), 'Troca de óleo e filtro')
    await user.type(within(serviceForm).getByLabelText('Valor (R$)'), '80')
    await user.click(within(serviceForm).getByRole('button', { name: 'Lançar serviço' }))
    expect(await screen.findByText('Troca de óleo e filtro')).toBeInTheDocument()
    expect(within(serviceForm).getByLabelText('Serviço')).toHaveValue('')

    const partForm = screen.getByRole('form', { name: 'Usar peça' })
    await user.click(await within(partForm).findByRole('button', { name: /Óleo 5W30 1L/ }))
    await user.clear(within(partForm).getByLabelText('Quantidade'))
    await user.type(within(partForm).getByLabelText('Quantidade'), '4')
    await user.click(within(partForm).getByRole('button', { name: 'Usar peça' }))
    expect(await screen.findByText('R$ 171,60')).toBeInTheDocument()
    expect(screen.getByText('R$ 251,60')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: 'Concluir OS' }))
    expect(screen.getByText(/envia o recibo por e-mail/)).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Sim' }))

    expect(await screen.findByRole('heading', { name: /OS #11/ })).toHaveTextContent('Concluída')
    expect(screen.queryByRole('form', { name: 'Lançar serviço' })).not.toBeInTheDocument()
    expect(calls.filter((c) => c.method === 'POST').map((c) => [c.path, c.body])).toEqual([
      ['/service-orders/o1/start', undefined],
      ['/service-orders/o1/services', { description: 'Troca de óleo e filtro', price: 80 }],
      ['/service-orders/o1/parts', { partId: 'p1', quantity: 4 }],
      ['/service-orders/o1/complete', undefined],
    ])
  })

  it('shows the reason when the API refuses', async () => {
    signIn('mecanico')
    fakeApi(({ method, path }) => {
      if (path.startsWith('/vehicles/')) return { status: 200, body: vehicle }
      if (path.startsWith('/parts')) return { status: 200, body: { items: [], page: 1, pageSize: 20, total: 0 } }
      if (path.endsWith('/activity')) return { status: 200, body: [] }
      if (method === 'GET') return { status: 200, body: { ...open, status: 'InProgress' } }
      return { status: 400, body: { title: 'Adicione pelo menos um serviço ou peça antes de concluir.' } }
    })
    const { user } = renderApp('/ordens/o1')

    await user.click(await screen.findByRole('button', { name: 'Concluir OS' }))
    await user.click(screen.getByRole('button', { name: 'Sim' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Adicione pelo menos um serviço ou peça')
  })

  it('reloads the order when someone else changed it first', async () => {
    signIn('atendente')
    let current: ServiceOrder = { ...open, status: 'InProgress' }
    fakeApi(({ method, path }) => {
      if (path.startsWith('/vehicles/')) return { status: 200, body: vehicle }
      if (path.startsWith('/parts')) return { status: 200, body: { items: [], page: 1, pageSize: 20, total: 0 } }
      if (path.endsWith('/activity')) return { status: 200, body: [] }
      if (method === 'GET') return { status: 200, body: current }
      current = { ...current, status: 'Done', finishedAt: '2026-12-13T16:00:00Z' }
      return { status: 409, body: { title: 'Outra pessoa alterou este registro agora. Tente de novo.' } }
    })
    const { user } = renderApp('/ordens/o1')

    await user.click(await screen.findByRole('button', { name: 'Cancelar OS' }))
    await user.click(screen.getByRole('button', { name: 'Sim' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Outra pessoa alterou')
    expect(await screen.findByRole('heading', { name: /OS #11/ })).toHaveTextContent('Concluída')
    expect(screen.queryByRole('button', { name: 'Cancelar OS' })).not.toBeInTheDocument()
  })
})
