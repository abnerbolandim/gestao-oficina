import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import type { Appointment, ServiceOrder, Vehicle } from '../api/types'
import { fakeApi, renderApp, signIn } from '../test/renderApp'
import { addDays, formatDay, isSunday, shopDay } from './dates'

const today = shopDay(new Date())
const day = [1, 2].map((ahead) => addDays(today, ahead)).find((candidate) => !isSunday(candidate))!

const uno: Vehicle = {
  id: 'v1',
  customerId: 'c1',
  customerName: 'Paula Andrade',
  plate: 'ABC1D23',
  brand: 'Fiat',
  model: 'Uno',
  year: 2012,
  createdAt: '2026-10-01T10:00:00Z',
}

const booked: Appointment = {
  id: 'a1',
  startsAt: `${day}T13:00:00Z`,
  reason: 'Revisão dos 40 mil km',
  status: 'Scheduled',
  serviceOrderId: null,
  vehicleId: 'v1',
  plate: 'ABC1D23',
  brand: 'Fiat',
  model: 'Uno',
  customerName: 'Paula Andrade',
  customerPhone: '19987654321',
}

const arrived: Appointment = {
  ...booked,
  id: 'a2',
  startsAt: `${day}T11:30:00Z`,
  reason: 'Troca de óleo',
  status: 'Arrived',
  serviceOrderId: 'o9',
  vehicleId: 'v2',
  plate: 'BRA2E19',
  brand: 'Fiat',
  model: 'Argo',
  customerName: 'Maria Souza',
}

const order: ServiceOrder = {
  id: 'o9',
  number: 40,
  vehicleId: 'v1',
  complaint: 'Revisão dos 40 mil km',
  status: 'Open',
  services: [],
  parts: [],
  total: 0,
  createdAt: `${day}T13:05:00Z`,
  startedAt: null,
  finishedAt: null,
}

describe('agenda page', () => {
  it('shows each day with the cars, owners and phones', async () => {
    signIn('mecanico')
    const calls = fakeApi(() => ({ status: 200, body: [arrived, booked] }))
    renderApp('/agenda')

    const column = await screen.findByRole('region', { name: formatDay(day) })
    expect(within(column).getByText('10:00')).toBeInTheDocument()
    expect(within(column).getByText('Paula Andrade · (19) 98765-4321')).toBeInTheDocument()
    expect(within(column).getByText('Revisão dos 40 mil km')).toBeInTheDocument()
    expect(within(column).getByText('Virou OS')).toBeInTheDocument()
    expect(within(column).getByRole('link', { name: 'Ver OS' })).toHaveAttribute('href', '/ordens/o9')
    expect(calls[0].path).toBe(`/appointments?from=${today}&days=7`)

    expect(screen.queryByRole('button', { name: 'Novo agendamento' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Carro chegou/ })).not.toBeInTheDocument()
  })

  it('books a car in a free time slot', async () => {
    signIn('atendente')
    const calls = fakeApi(({ method, path }) => {
      if (method === 'POST') return { status: 201, body: booked }
      if (path.startsWith('/vehicles')) return { status: 200, body: { items: [uno], page: 1, pageSize: 20, total: 1 } }
      if (path.startsWith('/appointments/slots'))
        return {
          status: 200,
          body: [
            { time: '08:00:00', booked: 2, available: false },
            { time: '08:30:00', booked: 0, available: true },
          ],
        }
      return { status: 200, body: [] }
    })
    const { user } = renderApp('/agenda')

    await user.click(await screen.findByRole('button', { name: 'Novo agendamento' }))
    const dialog = screen.getByRole('dialog', { name: 'Novo agendamento' })
    await user.type(within(dialog).getByLabelText('Veículo'), 'ABC')
    await user.click(await within(dialog).findByRole('button', { name: /ABC1D23/ }))
    fireEvent.change(within(dialog).getByLabelText('Dia'), { target: { value: day } })

    expect(await within(dialog).findByRole('button', { name: '08:00 indisponível' })).toBeDisabled()
    await user.click(within(dialog).getByRole('button', { name: '08:30' }))
    await user.type(within(dialog).getByLabelText('Motivo'), 'Revisão dos 40 mil km')
    await user.click(within(dialog).getByRole('button', { name: 'Agendar' }))

    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(calls.find((call) => call.method === 'POST')?.body).toEqual({
      vehicleId: 'v1',
      date: day,
      time: '08:30:00',
      reason: 'Revisão dos 40 mil km',
    })
  })

  it('does not book further than ninety days ahead', async () => {
    signIn('atendente')
    const calls = fakeApi(({ path }) => {
      if (path.startsWith('/vehicles')) return { status: 200, body: { items: [uno], page: 1, pageSize: 20, total: 1 } }
      if (path.startsWith('/appointments/slots')) return { status: 200, body: [{ time: '08:30:00', booked: 0, available: true }] }
      return { status: 200, body: [] }
    })
    const { user } = renderApp('/agenda')
    const lastDay = addDays(today, 90).split('-').reverse().join('/')

    await user.click(await screen.findByRole('button', { name: 'Novo agendamento' }))
    const dialog = screen.getByRole('dialog', { name: 'Novo agendamento' })
    await user.type(within(dialog).getByLabelText('Veículo'), 'ABC')
    await user.click(await within(dialog).findByRole('button', { name: /ABC1D23/ }))
    const dayBox = within(dialog).getByLabelText('Dia')
    fireEvent.change(dayBox, { target: { value: addDays(today, 120) } })
    await user.type(within(dialog).getByLabelText('Motivo'), 'Revisão')
    await user.click(within(dialog).getByRole('button', { name: 'Agendar' }))

    expect(dayBox).toHaveAccessibleDescription(`Escolha um dia até ${lastDay}.`)
    expect(calls.some((call) => call.method === 'POST')).toBe(false)
  })

  it('asks for a time before booking', async () => {
    signIn('atendente')
    fakeApi(({ path }) => {
      if (path.startsWith('/vehicles')) return { status: 200, body: { items: [uno], page: 1, pageSize: 20, total: 1 } }
      if (path.startsWith('/appointments/slots')) return { status: 200, body: [{ time: '08:30:00', booked: 0, available: true }] }
      return { status: 200, body: [] }
    })
    const { user } = renderApp('/agenda')

    await user.click(await screen.findByRole('button', { name: 'Novo agendamento' }))
    const dialog = screen.getByRole('dialog', { name: 'Novo agendamento' })
    await user.type(within(dialog).getByLabelText('Veículo'), 'ABC')
    await user.click(await within(dialog).findByRole('button', { name: /ABC1D23/ }))
    await user.type(within(dialog).getByLabelText('Motivo'), 'Revisão')
    await user.click(within(dialog).getByRole('button', { name: 'Agendar' }))

    expect(within(dialog).getByRole('alert')).toHaveTextContent('Escolha um horário.')
  })

  it('opens the service order when the car arrives', async () => {
    signIn('atendente')
    const calls = fakeApi(({ method, path }) => {
      if (path.endsWith('/open-order')) return { status: 201, body: order }
      if (path.startsWith('/service-orders/')) return { status: 200, body: order }
      if (path.startsWith('/vehicles/')) return { status: 200, body: uno }
      if (method === 'GET') return { status: 200, body: [booked] }
      return { status: 404 }
    })
    const { user } = renderApp('/agenda')

    await user.click(await screen.findByRole('button', { name: 'Carro chegou: ABC1D23' }))

    expect(await screen.findByRole('heading', { name: /OS #40/ })).toBeInTheDocument()
    expect(calls.some((call) => call.method === 'POST' && call.path === '/appointments/a1/open-order')).toBe(true)
  })

  it('cancels only after confirming', async () => {
    signIn('atendente')
    const calls = fakeApi(({ method }) =>
      method === 'POST' ? { status: 200, body: { ...booked, status: 'Cancelled' } } : { status: 200, body: [booked] },
    )
    const { user } = renderApp('/agenda')

    await user.click(await screen.findByRole('button', { name: 'Cancelar horário de ABC1D23' }))
    expect(calls.some((call) => call.method === 'POST')).toBe(false)
    await user.click(screen.getByRole('button', { name: 'Sim' }))

    await waitFor(() =>
      expect(calls.some((call) => call.method === 'POST' && call.path === '/appointments/a1/cancel')).toBe(true),
    )
  })

  it('highlights the arrival button only for cars due today', async () => {
    signIn('atendente')
    const dueToday: Appointment = { ...booked, id: 'a3', startsAt: `${today}T13:00:00Z`, plate: 'DUE1A23' }
    fakeApi(() => ({ status: 200, body: [dueToday, booked] }))
    renderApp('/agenda')

    expect(await screen.findByRole('button', { name: 'Carro chegou: DUE1A23' })).toHaveClass('primary')
    expect(screen.getByRole('button', { name: 'Carro chegou: ABC1D23' })).toHaveClass('ghost')
  })
})
