import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { ServiceOrderSummary } from '../api/types'
import { fakeApi, renderApp, signIn } from '../test/renderApp'

const order: ServiceOrderSummary = {
  id: 'o1',
  number: 11,
  status: 'InProgress',
  plate: 'ABC1D23',
  customerName: 'Paula Andrade',
  total: 251.6,
  createdAt: '2026-12-13T15:00:00Z',
}

const page = (items: ServiceOrderSummary[]) => ({ items, page: 1, pageSize: 20, total: items.length })

describe('orders page', () => {
  it('opens on the orders list after login', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 200, body: page([order]) }))
    const { router } = renderApp('/')

    const row = (await screen.findByText('#11')).closest('tr')!
    expect(router.state.location.pathname).toBe('/ordens')
    expect(within(row).getByText('Em andamento')).toBeInTheDocument()
    expect(within(row).getByText('R$ 251,60')).toBeInTheDocument()
  })

  it('filters by status', async () => {
    signIn('mecanico')
    const calls = fakeApi(() => ({ status: 200, body: page([order]) }))
    const { user } = renderApp('/ordens')
    await screen.findByText('#11')

    await user.click(screen.getByRole('button', { name: 'Concluída' }))

    expect(screen.getByRole('button', { name: 'Concluída' })).toHaveAttribute('aria-pressed', 'true')
    expect(calls.at(-1)?.path).toBe('/service-orders?page=1&pageSize=20&status=Done')
    expect(screen.queryByRole('button', { name: 'Nova OS' })).not.toBeInTheDocument()
  })

  it('goes to the order when a row is clicked', async () => {
    signIn('mecanico')
    fakeApi(() => ({ status: 200, body: page([order]) }))
    const { user, router } = renderApp('/ordens')

    await user.click(await screen.findByText('Paula Andrade'))

    expect(router.state.location.pathname).toBe('/ordens/o1')
  })
})
