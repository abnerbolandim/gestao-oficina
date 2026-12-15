import { screen, waitFor } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { renderApp, signIn } from '../test/renderApp'

const emptyPage = { items: [], page: 1, pageSize: 20, total: 0 }

function slowApi(delayMs: number) {
  vi.stubGlobal(
    'fetch',
    vi.fn<typeof fetch>(
      () =>
        new Promise((resolve) =>
          setTimeout(
            () =>
              resolve(
                new Response(JSON.stringify(emptyPage), {
                  status: 200,
                  headers: { 'Content-Type': 'application/json' },
                }),
              ),
            delayMs,
          ),
        ),
    ),
  )
}

describe('server wake notice', () => {
  it('tells a signed-in visitor that the server is waking up and hides once it answers', async () => {
    signIn('atendente')
    slowApi(4_500)
    renderApp('/clientes')

    expect(await screen.findByRole('status', {}, { timeout: 4_000 })).toHaveTextContent('Acordando o servidor')
    await waitFor(() => expect(screen.queryByRole('status')).not.toBeInTheDocument(), { timeout: 3_000 })
    expect(screen.getByRole('heading', { name: 'Clientes' })).toBeInTheDocument()
  }, 10_000)

  it('stays hidden when the server answers quickly', async () => {
    signIn('atendente')
    slowApi(50)
    renderApp('/clientes')

    expect(await screen.findByRole('heading', { name: 'Clientes' })).toBeInTheDocument()
    await new Promise((resolve) => setTimeout(resolve, 3_500))
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  }, 10_000)
})
