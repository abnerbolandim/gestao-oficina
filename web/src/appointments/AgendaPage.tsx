import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import type { Appointment, AppointmentStatus } from '../api/types'
import { useAuth } from '../auth/context'
import { formatPhone } from '../ui/format'
import { Modal } from '../ui/Modal'
import { agendaDays, useAgenda, useCancelAppointment, useCarArrived } from './api'
import { AppointmentForm } from './AppointmentForm'
import { addDays, formatDay, formatShortDay, isSunday, shopDay, shopTime } from './dates'
import { PageTitle } from '../layout/PageTitle'

const statusLabels: Record<AppointmentStatus, string> = {
  Scheduled: 'Marcado',
  Arrived: 'Virou OS',
  Cancelled: 'Cancelado',
}

export function AgendaPage() {
  const { session } = useAuth()
  const canBook = session?.role === 'atendente'
  const [today] = useState(() => shopDay(new Date()))
  const [from, setFrom] = useState(today)
  const [booking, setBooking] = useState(false)
  const { data, isPending, isError, error } = useAgenda(from)
  const days = Array.from({ length: agendaDays }, (_, i) => addDays(from, i)).filter((day) => !isSunday(day))

  return (
    <>
      <PageTitle text="Agenda" />
      <header className="page-header">
        <div>
          <h1>Agenda</h1>
          <p className="muted">Os carros marcados para os próximos dias.</p>
        </div>
        {canBook && (
          <button type="button" className="button primary" onClick={() => setBooking(true)}>
            Novo agendamento
          </button>
        )}
      </header>

      <div className="toolbar">
        <button
          type="button"
          className="button ghost small"
          aria-label="Semana anterior"
          onClick={() => setFrom(addDays(from, -agendaDays))}
        >
          ← Anterior
        </button>
        {from !== today && (
          <button type="button" className="button ghost small" onClick={() => setFrom(today)}>
            Hoje
          </button>
        )}
        <button
          type="button"
          className="button ghost small"
          aria-label="Próxima semana"
          onClick={() => setFrom(addDays(from, agendaDays))}
        >
          Próxima →
        </button>
        <span className="muted small">
          {formatShortDay(from)} a {formatShortDay(addDays(from, agendaDays - 1))}
        </span>
      </div>

      {isPending ? (
        <section className="card" aria-busy="true">
          <p className="empty">Carregando agenda…</p>
        </section>
      ) : isError ? (
        <section className="card">
          <p role="alert" className="empty form-error">
            {error.message}
          </p>
        </section>
      ) : (
        <div className="agenda">
          {days.map((day) => {
            const items = data.filter((appointment) => shopDay(appointment.startsAt) === day)
            return (
              <section
                key={day}
                className={`card agenda-day${day === today ? ' is-today' : ''}${items.length === 0 ? ' is-empty' : ''}`}
                aria-label={formatDay(day)}
              >
                <h2>
                  {formatDay(day)}
                  {day === today && <span className="badge badge-today">hoje</span>}
                </h2>
                {items.length === 0 ? (
                  <p className="muted small">Nenhum carro marcado.</p>
                ) : (
                  <ul className="agenda-list">
                    {items.map((appointment) => (
                      <AgendaRow key={appointment.id} appointment={appointment} canBook={canBook} due={day <= today} />
                    ))}
                  </ul>
                )}
              </section>
            )
          })}
        </div>
      )}

      {booking && (
        <Modal title="Novo agendamento" onClose={() => setBooking(false)}>
          <AppointmentForm
            onDone={(appointment) => {
              setBooking(false)
              const day = shopDay(appointment.startsAt)
              if (day < from || day > addDays(from, agendaDays - 1)) setFrom(day)
            }}
          />
        </Modal>
      )}
    </>
  )
}

function AgendaRow({ appointment, canBook, due }: { appointment: Appointment; canBook: boolean; due: boolean }) {
  const navigate = useNavigate()
  const arrived = useCarArrived()
  const cancel = useCancelAppointment()
  const [confirming, setConfirming] = useState(false)
  const error = arrived.error ?? cancel.error
  const scheduled = appointment.status === 'Scheduled'

  return (
    <li className={`agenda-row${appointment.status === 'Cancelled' ? ' is-cancelled' : ''}`}>
      <span className="agenda-time mono">{shopTime(appointment.startsAt)}</span>
      <div className="agenda-main">
        <p>
          <Link
            to={`/veiculos/${appointment.vehicleId}`}
            className="plate plate-link"
            aria-label={`Histórico de ${appointment.plate}`}
          >
            {appointment.plate}
          </Link>{' '}
          <strong>
            {appointment.brand} {appointment.model}
          </strong>
        </p>
        <p className="muted small">
          {appointment.customerName} · {formatPhone(appointment.customerPhone)}
        </p>
        <p className="agenda-reason">{appointment.reason}</p>
        {error && (
          <p role="alert" className="form-error">
            {error.message}
          </p>
        )}
      </div>
      <div className="agenda-actions">
        {!scheduled && <span className={`badge badge-${appointment.status}`}>{statusLabels[appointment.status]}</span>}
        {appointment.serviceOrderId && (
          <Link to={`/ordens/${appointment.serviceOrderId}`} className="button ghost small">
            Ver OS
          </Link>
        )}
        {canBook && scheduled && confirming && (
          <span className="confirm-box">
            Cancelar este horário?
            <button
              type="button"
              className="button small danger"
              disabled={cancel.isPending}
              onClick={() => cancel.mutate(appointment.id, { onSuccess: () => setConfirming(false) })}
            >
              Sim
            </button>
            <button type="button" className="button ghost small" onClick={() => setConfirming(false)}>
              Não
            </button>
          </span>
        )}
        {canBook && scheduled && !confirming && (
          <>
            <button
              type="button"
              className="button ghost small danger-text"
              aria-label={`Cancelar horário de ${appointment.plate}`}
              onClick={() => setConfirming(true)}
            >
              Cancelar
            </button>
            <button
              type="button"
              className={`button small ${due ? 'primary' : 'ghost'}`}
              aria-label={`Carro chegou: ${appointment.plate}`}
              disabled={arrived.isPending}
              onClick={() => arrived.mutate(appointment.id, { onSuccess: (order) => navigate(`/ordens/${order.id}`) })}
            >
              Carro chegou
            </button>
          </>
        )}
      </div>
    </li>
  )
}
