import { useState, type FormEvent } from 'react'
import type { Appointment, Vehicle } from '../api/types'
import { VehiclePicker } from '../vehicles/VehiclePicker'
import { useBook, useSlots } from './api'
import { isSunday, shopDay, slotLabel } from './dates'

export function AppointmentForm({ onDone }: { onDone: (appointment: Appointment) => void }) {
  const [today] = useState(() => shopDay(new Date()))
  const [vehicle, setVehicle] = useState<Vehicle | null>(null)
  const [date, setDate] = useState(today)
  const [time, setTime] = useState<string | null>(null)
  const [reason, setReason] = useState('')
  const [missing, setMissing] = useState<string | null>(null)
  const closed = date !== '' && isSunday(date)
  const slots = useSlots(date, date !== '' && !closed)
  const book = useBook()
  const noneFree = slots.data?.every((slot) => !slot.available) ?? false

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!vehicle) return setMissing('Escolha o veículo.')
    if (!time) return setMissing('Escolha um horário.')
    setMissing(null)
    book.mutate({ vehicleId: vehicle.id, date, time, reason: reason.trim() }, { onSuccess: onDone })
  }

  return (
    <form onSubmit={handleSubmit} className="stack">
      <VehiclePicker
        value={vehicle}
        onChange={(picked) => {
          setVehicle(picked)
          setMissing(null)
        }}
      />
      <label className="field">
        <span>Dia</span>
        <input
          type="date"
          required
          min={today}
          value={date}
          onChange={(e) => {
            setDate(e.target.value)
            setTime(null)
          }}
        />
      </label>

      <fieldset className="field slots">
        <legend>Horário</legend>
        {closed ? (
          <p className="muted small">A oficina não abre aos domingos.</p>
        ) : slots.isPending ? (
          <p className="muted small">Carregando horários…</p>
        ) : slots.isError ? (
          <p role="alert" className="form-error">
            {slots.error.message}
          </p>
        ) : noneFree ? (
          <p className="muted small">Nenhum horário livre neste dia.</p>
        ) : (
          <div className="slot-grid">
            {slots.data.map((slot) => (
              <button
                key={slot.time}
                type="button"
                className="slot"
                aria-pressed={time === slot.time}
                aria-label={slot.available ? slotLabel(slot.time) : `${slotLabel(slot.time)} indisponível`}
                disabled={!slot.available}
                onClick={() => {
                  setTime(slot.time)
                  setMissing(null)
                }}
              >
                {slotLabel(slot.time)}
              </button>
            ))}
          </div>
        )}
      </fieldset>

      <label className="field">
        <span>Motivo</span>
        <textarea
          required
          rows={2}
          placeholder="Ex.: revisão dos 40 mil km"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
        />
      </label>

      {(missing || book.error) && (
        <p role="alert" className="form-error">
          {missing ?? book.error?.message}
        </p>
      )}

      <div className="form-actions">
        <button type="submit" className="button primary" disabled={book.isPending}>
          {book.isPending ? 'Agendando…' : 'Agendar'}
        </button>
      </div>
    </form>
  )
}
