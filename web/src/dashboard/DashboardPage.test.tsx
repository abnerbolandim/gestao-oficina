import { fireEvent, screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { Dashboard } from '../api/types'
import { fakeApi, renderApp, signIn } from '../test/renderApp'

const dashboard: Dashboard = {
  revenueThisMonth: 1409,
  revenueLastMonth: 1000,
  doneThisMonth: 10,
  averageTicket: 140.9,
  open: 3,
  inProgress: 1,
  weeks: [
    { weekStart: '2026-11-30', revenue: 300, orders: 2 },
    { weekStart: '2026-12-07', revenue: 1109, orders: 8 },
  ],
  lowStock: [
    { id: 'p1', name: 'Amortecedor dianteiro', sku: 'AMORT', price: 389, stock: 0 },
    { id: 'p2', name: 'Bateria 60Ah', sku: 'BAT', price: 549, stock: 1 },
  ],
  waiting: [
    {
      id: 'o1',
      number: 21,
      status: 'InProgress',
      plate: 'JKL4M56',
      customerName: 'Carlos Oliveira',
      total: 287.1,
      createdAt: '2026-12-04T13:20:00Z',
    },
  ],
}

describe('dashboard page', () => {
  it('opens after login and shows the month numbers', async () => {
    signIn('mecanico')
    fakeApi(() => ({ status: 200, body: dashboard }))
    renderApp('/')

    const stats = await screen.findByRole('region', { name: 'Números do mês' })
    expect(within(stats).getByText('R$ 1.409,00')).toBeInTheDocument()
    expect(within(stats).getByText((_, el) => el?.tagName === 'P' && el.textContent === 'Mês passado: R$ 1.000,00')).toBeInTheDocument()
    expect(within(stats).getByText('R$ 140,90')).toBeInTheDocument()
    expect(within(stats).getByText('3 abertas · 1 em andamento')).toBeInTheDocument()
  })

  it('lists the weeks in a table for screen readers', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 200, body: dashboard }))
    renderApp('/resumo')

    const table = await screen.findByRole('table', { name: 'Faturamento por semana' })
    const rows = within(table).getAllByRole('row')
    expect(rows).toHaveLength(3)
    expect(within(rows[2]!).getByText('R$ 1.109,00')).toBeInTheDocument()
  })

  it('links the waiting cars and flags the parts running out', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 200, body: dashboard }))
    renderApp('/resumo')

    const waiting = await screen.findByRole('link', { name: /#21/ })
    expect(waiting).toHaveAttribute('href', '/ordens/o1')
    expect(screen.getByText('Acabou')).toBeInTheDocument()
    expect(screen.getByText('1 restante')).toBeInTheDocument()
  })

  it('shows the week details when a bar is tapped and hides them on a second tap', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 200, body: dashboard }))
    const { container } = renderApp('/resumo')

    await screen.findByRole('table', { name: 'Faturamento por semana' })
    const slot = container.querySelector('[data-week="2026-11-30"]')!
    fireEvent.click(slot)
    expect(slot).toHaveClass('is-picked')
    expect(within(slot as HTMLElement).getByText('2 OS concluídas')).toBeInTheDocument()

    fireEvent.click(slot)
    expect(slot).not.toHaveClass('is-picked')
  })
})
