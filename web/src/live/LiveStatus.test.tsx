import { act, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { ServiceOrderSummary } from '../api/types'
import { currentLive } from '../test/fakeLive'
import { fakeApi, renderApp, signIn } from '../test/renderApp'

const order = (number: number): ServiceOrderSummary => ({
  id: `o${number}`,
  number,
  status: 'InProgress',
  plate: 'ABC1D23',
  customerName: 'Paula Andrade',
  total: 100,
  createdAt: '2026-12-13T15:00:00Z',
})

function shopWithOrders() {
  const orders = [order(11)]
  const calls = fakeApi(() => ({ status: 200, body: { items: orders, page: 1, pageSize: 20, total: orders.length } }))
  return { orders, calls }
}

describe('live updates', () => {
  it('shows the new order when someone else opens one', async () => {
    signIn('atendente')
    const { orders } = shopWithOrders()
    renderApp('/ordens')
    await screen.findByText('#11')
    expect(await screen.findByText('Ao vivo')).toBeInTheDocument()
    expect(currentLive().token()).toBe('token-atendente')

    orders.unshift(order(12))
    act(() => currentLive().emit(['orders']))

    expect(await screen.findByText('#12')).toBeInTheDocument()
  })

  it('leaves the screen alone when an unrelated area changes', async () => {
    signIn('mecanico')
    const calls = fakeApi(() => ({ status: 200, body: { items: [], page: 1, pageSize: 20, total: 0 } }))
    renderApp('/pecas')
    await screen.findByText('Ao vivo')
    await act(() => new Promise((resolve) => setTimeout(resolve, 50)))
    const before = calls.length

    act(() => currentLive().emit(['customers', 'unknown']))
    await act(() => new Promise((resolve) => setTimeout(resolve, 50)))

    expect(calls.length).toBe(before)
    expect(before).toBeGreaterThan(0)
  })

  it('says it is reconnecting and reloads the screen when the connection comes back', async () => {
    signIn('atendente')
    const { orders } = shopWithOrders()
    renderApp('/ordens')
    await screen.findByText('Ao vivo')

    act(() => currentLive().drop())
    expect(screen.getByText('Conectando…')).toBeInTheDocument()

    orders.unshift(order(13))
    act(() => currentLive().restore())

    expect(await screen.findByText('Ao vivo')).toBeInTheDocument()
    expect(await screen.findByText('#13')).toBeInTheDocument()
  })

  it('stops listening after logging out', async () => {
    signIn('atendente')
    shopWithOrders()
    const { user } = renderApp('/ordens')
    await screen.findByText('Ao vivo')
    const live = currentLive()

    await user.click(screen.getByRole('button', { name: 'Sair' }))

    expect(live.stopped).toBe(true)
  })
})
