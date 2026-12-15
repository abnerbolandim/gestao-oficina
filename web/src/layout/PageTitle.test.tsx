import { screen, waitFor } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { fakeApi, renderApp, signIn } from '../test/renderApp'

describe('page title', () => {
  it('names the open page in the browser tab', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 200, body: { items: [], page: 1, pageSize: 20, total: 0 } }))
    const { user } = renderApp('/clientes')

    await screen.findByRole('heading', { name: 'Clientes' })
    await waitFor(() => expect(document.title).toBe('Clientes · Oficina Modelo'))

    await user.click(screen.getByRole('link', { name: 'Veículos' }))
    await screen.findByRole('heading', { name: 'Veículos' })
    await waitFor(() => expect(document.title).toBe('Veículos · Oficina Modelo'))
  })
})
