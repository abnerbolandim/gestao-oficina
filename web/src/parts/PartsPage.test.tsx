import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { Part } from '../api/types'
import { fakeApi, renderApp, signIn } from '../test/renderApp'

const filtro: Part = { id: 'p1', name: 'Filtro de óleo', sku: 'FO-100', price: 39.9, stock: 1 }
const pastilha: Part = { id: 'p2', name: 'Pastilha de freio', sku: 'PF-200', price: 120, stock: 12 }

const page = <T,>(items: T[]) => ({ items, page: 1, pageSize: 20, total: items.length })

describe('parts page', () => {
  it('lists parts and flags the ones running out', async () => {
    signIn('mecanico')
    fakeApi(() => ({ status: 200, body: page([filtro, pastilha]) }))
    renderApp('/pecas')

    const low = (await screen.findByText('Filtro de óleo')).closest('tr')!
    expect(within(low).getByText('Baixo')).toBeInTheDocument()
    expect(within(low).getByText('R$ 39,90')).toBeInTheDocument()
    const fine = screen.getByText('Pastilha de freio').closest('tr')!
    expect(within(fine).queryByText('Baixo')).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Nova peça' })).not.toBeInTheDocument()
  })

  it('asks the API only for low stock when filtered', async () => {
    signIn('atendente')
    const calls = fakeApi(() => ({ status: 200, body: page([filtro]) }))
    const { user } = renderApp('/pecas')

    await screen.findByText('Filtro de óleo')
    await user.click(screen.getByRole('button', { name: 'Estoque baixo' }))

    await waitFor(() => expect(calls.at(-1)?.path).toContain('lowStock=true'))
    expect(screen.getByRole('button', { name: 'Estoque baixo' })).toHaveAttribute('aria-pressed', 'true')
  })

  it('registers a new part', async () => {
    signIn('atendente')
    const calls = fakeApi(({ method }) =>
      method === 'POST' ? { status: 201, body: pastilha } : { status: 200, body: page([]) },
    )
    const { user } = renderApp('/pecas')

    await user.click(await screen.findByRole('button', { name: 'Nova peça' }))
    const dialog = screen.getByRole('dialog', { name: 'Nova peça' })
    await user.type(within(dialog).getByLabelText('Nome da peça'), 'Pastilha de freio')
    await user.type(within(dialog).getByLabelText('Código'), 'pf-200')
    await user.type(within(dialog).getByLabelText('Preço (R$)'), '120')
    await user.clear(within(dialog).getByLabelText('Estoque inicial'))
    await user.type(within(dialog).getByLabelText('Estoque inicial'), '12')
    await user.click(within(dialog).getByRole('button', { name: 'Cadastrar peça' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(calls.find((c) => c.method === 'POST')?.body).toEqual({
      name: 'Pastilha de freio',
      sku: 'PF-200',
      price: 120,
      stock: 12,
    })
  })

  it('accepts only letters, numbers, hyphens and dots in the code', async () => {
    signIn('atendente')
    const calls = fakeApi(() => ({ status: 200, body: page([]) }))
    const { user } = renderApp('/pecas')

    await user.click(await screen.findByRole('button', { name: 'Nova peça' }))
    const dialog = screen.getByRole('dialog', { name: 'Nova peça' })
    const code = within(dialog).getByLabelText('Código')
    await user.type(within(dialog).getByLabelText('Nome da peça'), 'Pastilha de freio')
    await user.type(code, '\\parts')
    await user.type(within(dialog).getByLabelText('Preço (R$)'), '120')
    await user.click(within(dialog).getByRole('button', { name: 'Cadastrar peça' }))

    expect(await within(dialog).findByText('Use só letras, números, hífen e ponto.')).toBeInTheDocument()
    expect(code).toHaveFocus()
    expect(calls.some((c) => c.method === 'POST')).toBe(false)
  })

  it('restocks a part', async () => {
    signIn('atendente')
    const calls = fakeApi(({ method }) =>
      method === 'POST' ? { status: 200, body: { ...filtro, stock: 6 } } : { status: 200, body: page([filtro]) },
    )
    const { user } = renderApp('/pecas')

    await user.click(await screen.findByRole('button', { name: 'Repor Filtro de óleo' }))
    const dialog = screen.getByRole('dialog', { name: 'Repor estoque' })
    await user.type(within(dialog).getByLabelText('Quantas chegaram?'), '5')
    expect(within(dialog).getByText('Vai ficar com 6.')).toBeInTheDocument()
    await user.click(within(dialog).getByRole('button', { name: 'Repor estoque' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    const post = calls.find((c) => c.method === 'POST')
    expect(post?.path).toBe('/parts/p1/restock')
    expect(post?.body).toEqual({ quantity: 5 })
  })
})
