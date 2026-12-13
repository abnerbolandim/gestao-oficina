import { screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { Customer, Vehicle } from '../api/types'
import { fakeApi, renderApp, signIn } from '../test/renderApp'

const uno: Vehicle = {
  id: 'v1',
  customerId: 'c1',
  customerName: 'Paula Andrade',
  plate: 'ABC1D23',
  brand: 'Fiat',
  model: 'Uno',
  year: 2012,
  createdAt: '2026-12-01T10:00:00Z',
}

const paula: Customer = {
  id: 'c1',
  name: 'Paula Andrade',
  cpf: '52998224725',
  phone: '19987654321',
  email: null,
  createdAt: '2026-12-01T10:00:00Z',
}

const page = <T,>(items: T[]) => ({ items, page: 1, pageSize: 20, total: items.length })

describe('vehicles page', () => {
  it('lists vehicles with plate and owner', async () => {
    signIn('mecanico')
    fakeApi(() => ({ status: 200, body: page([uno]) }))
    renderApp('/veiculos')

    const row = (await screen.findByText('ABC1D23')).closest('tr')!
    expect(within(row).getByText('Fiat Uno')).toBeInTheDocument()
    expect(within(row).getByText('Paula Andrade')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Novo veículo' })).not.toBeInTheDocument()
  })

  it('registers a vehicle after picking the owner', async () => {
    signIn('atendente')
    const calls = fakeApi(({ method, path }) => {
      if (method === 'POST') return { status: 201, body: uno }
      if (path.startsWith('/customers')) return { status: 200, body: page([paula]) }
      return { status: 200, body: page([]) }
    })
    const { user } = renderApp('/veiculos')

    await user.click(await screen.findByRole('button', { name: 'Novo veículo' }))
    const dialog = screen.getByRole('dialog', { name: 'Novo veículo' })

    await user.type(within(dialog).getByLabelText('Placa'), 'abc-1d23')
    expect(within(dialog).getByLabelText('Placa')).toHaveValue('ABC1D23')
    await user.type(within(dialog).getByLabelText('Ano'), '2012')
    await user.type(within(dialog).getByLabelText('Marca'), 'Fiat')
    await user.type(within(dialog).getByLabelText('Modelo'), 'Uno')

    await user.click(within(dialog).getByRole('button', { name: 'Cadastrar veículo' }))
    expect(within(dialog).getByRole('alert')).toHaveTextContent('Escolha o dono do veículo.')

    await user.click(await within(dialog).findByRole('button', { name: /Paula Andrade/ }))
    await user.click(within(dialog).getByRole('button', { name: 'Cadastrar veículo' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(calls.find((c) => c.method === 'POST')?.body).toEqual({
      customerId: 'c1',
      plate: 'ABC1D23',
      brand: 'Fiat',
      model: 'Uno',
      year: 2012,
    })
  })

  it('edits only brand, model and year', async () => {
    signIn('atendente')
    const calls = fakeApi(({ method }) =>
      method === 'PUT' ? { status: 200, body: { ...uno, year: 2013 } } : { status: 200, body: page([uno]) },
    )
    const { user } = renderApp('/veiculos')

    await user.click(await screen.findByRole('button', { name: 'Editar ABC1D23' }))
    const dialog = screen.getByRole('dialog', { name: 'Editar veículo' })
    expect(within(dialog).getByLabelText('Placa')).toBeDisabled()
    await user.clear(within(dialog).getByLabelText('Ano'))
    await user.type(within(dialog).getByLabelText('Ano'), '2013')
    await user.click(within(dialog).getByRole('button', { name: 'Salvar alterações' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(calls.find((c) => c.method === 'PUT')).toEqual({
      method: 'PUT',
      path: '/vehicles/v1',
      body: { brand: 'Fiat', model: 'Uno', year: 2013 },
    })
  })
})
