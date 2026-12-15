import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { ServiceOrder, Vehicle, VehicleHistory } from '../api/types'
import { fakeApi, renderApp, signIn } from '../test/renderApp'

const uno: Vehicle = {
  id: 'v1',
  customerId: 'c1',
  customerName: 'Paula Andrade',
  plate: 'ABC1D23',
  brand: 'Fiat',
  model: 'Uno',
  year: 2012,
  createdAt: '2026-10-01T10:00:00Z',
}

const oilChange: ServiceOrder = {
  id: 'o1',
  number: 8,
  vehicleId: 'v1',
  complaint: 'Troca de óleo',
  status: 'Done',
  services: [{ id: 's1', description: 'Mão de obra', price: 80 }],
  parts: [{ id: 'i1', partId: 'p1', partName: 'Óleo 5W30 1L', quantity: 4, unitPrice: 42.9, subtotal: 171.6 }],
  total: 251.6,
  createdAt: '2026-11-10T13:00:00Z',
  startedAt: '2026-11-10T13:30:00Z',
  finishedAt: '2026-11-10T16:00:00Z',
}

const waiting: ServiceOrder = {
  id: 'o2',
  number: 15,
  vehicleId: 'v1',
  complaint: 'Barulho na suspensão',
  status: 'Open',
  services: [],
  parts: [],
  total: 0,
  createdAt: '2026-12-12T14:00:00Z',
  startedAt: null,
  finishedAt: null,
}

const cancelled: ServiceOrder = {
  ...waiting,
  id: 'o3',
  number: 12,
  complaint: 'Ar-condicionado fraco',
  status: 'Cancelled',
  services: [{ id: 's2', description: 'Carga de gás', price: 180 }],
  total: 180,
  finishedAt: '2026-12-01T12:00:00Z',
}

const history: VehicleHistory = {
  vehicle: uno,
  visits: 1,
  totalSpent: 251.6,
  lastVisit: '2026-11-10T16:00:00Z',
  orders: [waiting, cancelled, oilChange],
}

describe('vehicle history page', () => {
  it('sums up the visits and lists what was done in each one', async () => {
    signIn('mecanico')
    const calls = fakeApi(() => ({ status: 200, body: history }))
    renderApp('/veiculos/v1')

    expect(await screen.findByRole('heading', { name: /ABC1D23 Fiat Uno/ })).toBeInTheDocument()
    expect(screen.getByText('2012 · de Paula Andrade')).toBeInTheDocument()
    expect(calls[0].path).toBe('/vehicles/v1/history')

    const summary = screen.getByRole('region', { name: 'Resumo do veículo' })
    expect(within(summary).getByText('R$ 251,60')).toBeInTheDocument()
    expect(within(summary).getByText('10/11/2026')).toBeInTheDocument()

    const [newest, dropped, oldest] = screen.getAllByRole('listitem').filter((item) => item.classList.contains('history-item'))
    expect(within(newest).getByRole('link', { name: 'OS #15' })).toHaveAttribute('href', '/ordens/o2')
    expect(within(newest).getByText('Nada lançado nesta OS.')).toBeInTheDocument()

    expect(within(dropped).getByText(/Não cobrado/).parentElement).toHaveTextContent('Não cobrado: R$ 180,00')

    const items = within(oldest).getByRole('list', { name: 'Itens da OS #8' })
    expect(within(items).getByText('Mão de obra')).toBeInTheDocument()
    expect(within(items).getByText('4× Óleo 5W30 1L')).toBeInTheDocument()
    expect(within(oldest).getByText('Concluída')).toBeInTheDocument()
  })

  it('says so when the car never came in', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 200, body: { ...history, visits: 0, totalSpent: 0, lastVisit: null, orders: [] } }))
    renderApp('/veiculos/v1')

    expect(await screen.findByText('Este carro ainda não passou pela oficina.')).toBeInTheDocument()
    expect(screen.getByText('nenhuma OS concluída ainda')).toBeInTheDocument()
  })

  it('opens from the plate in the vehicle list', async () => {
    signIn('atendente')
    fakeApi(({ path }) =>
      path.endsWith('/history')
        ? { status: 200, body: history }
        : { status: 200, body: { items: [uno], page: 1, pageSize: 20, total: 1 } },
    )
    const { user } = renderApp('/veiculos')

    await user.click(await screen.findByRole('link', { name: 'Histórico de ABC1D23' }))

    expect(await screen.findByRole('heading', { name: /ABC1D23 Fiat Uno/ })).toBeInTheDocument()
  })
})
