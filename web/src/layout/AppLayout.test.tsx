import { screen, waitFor } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { fakeApi, renderApp, signIn } from '../test/renderApp'

describe('app layout', () => {
  it('offers a skip link as the first stop of the keyboard', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 200, body: { items: [], page: 1, pageSize: 20, total: 0 } }))
    const { user } = renderApp('/clientes')
    await screen.findByRole('heading', { name: 'Clientes' })

    await user.tab()

    const skip = screen.getByRole('link', { name: 'Pular para o conteúdo' })
    expect(skip).toHaveFocus()
    expect(skip).toHaveAttribute('href', '#conteudo')
    expect(screen.getByRole('main')).toHaveAttribute('id', 'conteudo')
  })

  it('moves the focus to the new page after a menu click', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 200, body: { items: [], page: 1, pageSize: 20, total: 0 } }))
    const { user } = renderApp('/clientes')
    await screen.findByRole('heading', { name: 'Clientes' })
    expect(screen.getByRole('main')).not.toHaveFocus()

    await user.click(screen.getByRole('link', { name: 'Veículos' }))

    await screen.findByRole('heading', { name: 'Veículos' })
    await waitFor(() => expect(screen.getByRole('main')).toHaveFocus())
  })
})
