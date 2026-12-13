import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { fakeApi, renderApp } from '../test/renderApp'

const emptyPage = { items: [], page: 1, pageSize: 20, total: 0 }

describe('login', () => {
  it('sends visitors without a session to the login page', async () => {
    fakeApi(() => ({ status: 200, body: emptyPage }))
    const { router } = renderApp('/clientes')

    expect(await screen.findByRole('heading', { name: 'Entrar no painel' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/login')
  })

  it('logs in with a demo account and opens the page the visitor wanted', async () => {
    const calls = fakeApi(({ path }) =>
      path === '/auth/login'
        ? {
            status: 200,
            body: {
              token: 'jwt',
              expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
              name: 'Ana Atendente',
              role: 'atendente',
            },
          }
        : { status: 200, body: emptyPage },
    )
    const { user, router } = renderApp('/clientes')

    await user.click(await screen.findByRole('button', { name: /Atendente/ }))
    await user.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(await screen.findByRole('heading', { name: 'Clientes' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/clientes')
    expect(calls[0]).toEqual({
      method: 'POST',
      path: '/auth/login',
      body: { email: 'atendente@oficina.dev', password: 'Oficina@123' },
    })
    expect(screen.getByText('Ana Atendente')).toBeInTheDocument()
  })

  it('shows the message from the API when the password is wrong', async () => {
    fakeApi(() => ({ status: 401, body: { title: 'E-mail ou senha incorretos.' } }))
    const { user } = renderApp('/login')

    await user.type(screen.getByLabelText('E-mail'), 'ana@oficina.dev')
    await user.type(screen.getByLabelText('Senha'), 'errada')
    await user.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('E-mail ou senha incorretos.')
  })

  it('explains the rate limit in plain words', async () => {
    fakeApi(() => ({ status: 429 }))
    const { user } = renderApp('/login')

    await user.type(screen.getByLabelText('E-mail'), 'ana@oficina.dev')
    await user.type(screen.getByLabelText('Senha'), 'qualquer')
    await user.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Espere um minuto')
  })
})
