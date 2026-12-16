import { useState } from 'react'
import type { ServiceOrder, Vehicle } from '../api/types'
import { VehiclePicker } from '../vehicles/VehiclePicker'
import { useFormErrors } from '../ui/useFormErrors'
import { useOpenOrder } from './api'

export function NewOrderForm({ onDone }: { onDone: (order: ServiceOrder) => void }) {
  const [vehicle, setVehicle] = useState<Vehicle | null>(null)
  const [complaint, setComplaint] = useState('')
  const [vehicleMissing, setVehicleMissing] = useState(false)
  const open = useOpenOrder()
  const check = useFormErrors(handleSubmit)

  function handleSubmit() {
    if (!vehicle) {
      setVehicleMissing(true)
      return
    }
    open.mutate({ vehicleId: vehicle.id, complaint: complaint.trim() }, { onSuccess: onDone })
  }

  return (
    <form {...check.form} className="stack">
      <VehiclePicker
        value={vehicle}
        onChange={(picked) => {
          setVehicle(picked)
          setVehicleMissing(false)
        }}
      />
      <label className="field">
        <span>O que o cliente relatou</span>
        <textarea
          {...check.field('complaint')}
          required
          rows={3}
          placeholder="Ex.: barulho na suspensão dianteira ao passar em lombada"
          value={complaint}
          onChange={(e) => setComplaint(e.target.value)}
        />
        {check.error('complaint')}
      </label>

      {(vehicleMissing || open.error) && (
        <p role="alert" className="form-error">
          {vehicleMissing ? 'Escolha o veículo.' : open.error?.message}
        </p>
      )}

      <div className="form-actions">
        <button type="submit" className="button primary" disabled={open.isPending}>
          {open.isPending ? 'Abrindo…' : 'Abrir ordem de serviço'}
        </button>
      </div>
    </form>
  )
}
