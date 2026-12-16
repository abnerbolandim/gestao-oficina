import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { Customer } from '../api/types'
import { fakeApi, renderApp, signIn } from '../test/renderApp'

const paula: Customer = {
  id: 'c1',
  name: 'Paula Andrade',
  cpf: '52998224725',
  phone: '19987654321',
  email: 'paula@exemplo.com',
  createdAt: '2026-12-01T10:00:00Z',
}

const page = (items: Customer[]) => ({ items, page: 1, pageSize: 20, total: items.length })

describe('customers page', () => {
  it('lists customers with CPF and phone masked', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 200, body: page([paula]) }))
    renderApp('/clientes')

    const row = (await screen.findByText('Paula Andrade')).closest('tr')!
    expect(within(row).getByText('529.982.247-25')).toBeInTheDocument()
    expect(within(row).getByText('(19) 98765-4321')).toBeInTheDocument()
    expect(screen.getByText('1–1 de 1')).toBeInTheDocument()
  })

  it('searches by what the user types', async () => {
    signIn('atendente')
    const calls = fakeApi(({ path }) => ({ status: 200, body: page(path.includes('search') ? [] : [paula]) }))
    const { user } = renderApp('/clientes')
    await screen.findByText('Paula Andrade')

    await user.type(screen.getByRole('searchbox', { name: 'Buscar clientes' }), 'joão')

    expect(await screen.findByText('Nenhum cliente encontrado para “joão”.')).toBeInTheDocument()
    expect(calls.at(-1)?.path).toBe('/customers?page=1&pageSize=20&search=jo%C3%A3o')
  })

  it('clears a search that found nothing and goes back to the search box', async () => {
    signIn('atendente')
    fakeApi(({ path }) => ({ status: 200, body: page(path.includes('search') ? [] : [paula]) }))
    const { user } = renderApp('/clientes')
    await screen.findByText('Paula Andrade')
    const box = screen.getByRole('searchbox', { name: 'Buscar clientes' })

    await user.type(box, 'joão')
    await user.click(await screen.findByRole('button', { name: 'Limpar busca' }))

    expect(box).toHaveValue('')
    expect(box).toHaveFocus()
    expect(await screen.findByText('Paula Andrade')).toBeInTheDocument()
  })

  it('shows what is missing under each field instead of the browser bubble', async () => {
    signIn('atendente')
    const calls = fakeApi(() => ({ status: 200, body: page([]) }))
    const { user } = renderApp('/clientes')

    await user.click(await screen.findByRole('button', { name: 'Novo cliente' }))
    const dialog = screen.getByRole('dialog', { name: 'Novo cliente' })
    await user.type(within(dialog).getByRole('textbox', { name: /E-mail/ }), 'paula@')
    await user.click(within(dialog).getByRole('button', { name: 'Cadastrar cliente' }))

    const name = within(dialog).getByRole('textbox', { name: 'Nome completo' })
    expect(name).toHaveFocus()
    expect(name).toHaveAttribute('aria-invalid', 'true')
    expect(name).toHaveAccessibleDescription('Preencha este campo.')
    expect(within(dialog).getByRole('textbox', { name: /E-mail/ })).toHaveAccessibleDescription(
      'Digite um e-mail válido.',
    )
    expect(calls.some((c) => c.method === 'POST')).toBe(false)

    await user.type(name, 'P')
    expect(name).not.toHaveAttribute('aria-invalid')
    expect(name).not.toHaveAccessibleDescription()
  })

  it('creates a customer sending only the digits of CPF and phone', async () => {
    signIn('atendente')
    const calls = fakeApi(({ method }) =>
      method === 'POST' ? { status: 201, body: paula } : { status: 200, body: page([]) },
    )
    const { user } = renderApp('/clientes')

    await user.click(await screen.findByRole('button', { name: 'Novo cliente' }))
    const dialog = screen.getByRole('dialog', { name: 'Novo cliente' })
    await user.type(within(dialog).getByLabelText('Nome completo'), 'Paula Andrade')
    await user.type(within(dialog).getByLabelText('CPF'), '52998224725')
    await user.type(within(dialog).getByLabelText('Telefone'), '19987654321')
    expect(within(dialog).getByLabelText('CPF')).toHaveValue('529.982.247-25')
    await user.click(within(dialog).getByRole('button', { name: 'Cadastrar cliente' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(calls.find((c) => c.method === 'POST')?.body).toEqual({
      name: 'Paula Andrade',
      cpf: '52998224725',
      phone: '19987654321',
      email: null,
    })
  })

  it('keeps the form open and shows the API error when the CPF already exists', async () => {
    signIn('atendente')
    fakeApi(({ method }) =>
      method === 'POST'
        ? { status: 409, body: { title: 'Já existe um cliente com este CPF.' } }
        : { status: 200, body: page([]) },
    )
    const { user } = renderApp('/clientes')

    await user.click(await screen.findByRole('button', { name: 'Novo cliente' }))
    const dialog = screen.getByRole('dialog')
    await user.type(within(dialog).getByLabelText('Nome completo'), 'Paula Andrade')
    await user.type(within(dialog).getByLabelText('CPF'), '52998224725')
    await user.type(within(dialog).getByLabelText('Telefone'), '19987654321')
    await user.click(within(dialog).getByRole('button', { name: 'Cadastrar cliente' }))

    expect(await within(dialog).findByRole('alert')).toHaveTextContent('Já existe um cliente com este CPF.')
  })

  it('hides create and edit from the mechanic', async () => {
    signIn('mecanico')
    fakeApi(() => ({ status: 200, body: page([paula]) }))
    renderApp('/clientes')

    await screen.findByText('Paula Andrade')
    expect(screen.queryByRole('button', { name: 'Novo cliente' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Editar/ })).not.toBeInTheDocument()
  })

  it('logs out when the API says the token is no longer valid', async () => {
    signIn('atendente')
    fakeApi(() => ({ status: 401 }))
    const { router } = renderApp('/clientes')

    expect(await screen.findByRole('heading', { name: 'Entrar no painel' })).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/login')
  })
})
