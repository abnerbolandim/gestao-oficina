import { useState } from 'react'
import type { Vehicle } from '../api/types'
import { CustomerPicker, type PickedCustomer } from '../customers/CustomerPicker'
import { formatPlate } from '../ui/format'
import { useFormErrors } from '../ui/useFormErrors'
import { useDeleteVehicle, useSaveVehicle } from './api'

type VehicleFormProps = {
  vehicle?: Vehicle
  onDone: () => void
}

const maxYear = new Date().getFullYear() + 1

export function VehicleForm({ vehicle, onDone }: VehicleFormProps) {
  const [owner, setOwner] = useState<PickedCustomer | null>(
    vehicle ? { id: vehicle.customerId, name: vehicle.customerName } : null,
  )
  const [plate, setPlate] = useState(vehicle?.plate ?? '')
  const [brand, setBrand] = useState(vehicle?.brand ?? '')
  const [model, setModel] = useState(vehicle?.model ?? '')
  const [year, setYear] = useState(vehicle ? String(vehicle.year) : '')
  const [confirmingDelete, setConfirmingDelete] = useState(false)
  const [ownerMissing, setOwnerMissing] = useState(false)
  const save = useSaveVehicle()
  const remove = useDeleteVehicle()
  const editing = Boolean(vehicle)
  const error = save.error ?? remove.error
  const check = useFormErrors(handleSubmit)

  function handleSubmit() {
    if (!owner) {
      setOwnerMissing(true)
      return
    }
    save.mutate(
      {
        id: vehicle?.id,
        input: { customerId: owner.id, plate, brand: brand.trim(), model: model.trim(), year: Number(year) },
      },
      { onSuccess: onDone },
    )
  }

  return (
    <form {...check.form} className="stack">
      {editing ? (
        <div className="field">
          <span>Dono</span>
          <div className="picked">
            <strong>{vehicle?.customerName}</strong>
          </div>
        </div>
      ) : (
        <CustomerPicker
          value={owner}
          onChange={(customer) => {
            setOwner(customer)
            setOwnerMissing(false)
          }}
        />
      )}
      <div className="row">
        <label className="field">
          <span>Placa</span>
          <input
            {...check.field('plate')}
            required
            className="plate-input"
            placeholder="ABC1D23"
            disabled={editing}
            minLength={7}
            value={plate}
            onChange={(e) => setPlate(formatPlate(e.target.value))}
          />
          {check.error('plate')}
        </label>
        <label className="field">
          <span>Ano</span>
          <input
            {...check.field('year')}
            required
            type="number"
            inputMode="numeric"
            min={1950}
            max={maxYear}
            value={year}
            onChange={(e) => setYear(e.target.value)}
          />
          {check.error('year')}
        </label>
      </div>
      <div className="row">
        <label className="field">
          <span>Marca</span>
          <input {...check.field('brand')} required placeholder="Fiat" value={brand} onChange={(e) => setBrand(e.target.value)} />
          {check.error('brand')}
        </label>
        <label className="field">
          <span>Modelo</span>
          <input {...check.field('model')} required placeholder="Uno" value={model} onChange={(e) => setModel(e.target.value)} />
          {check.error('model')}
        </label>
      </div>

      {(ownerMissing || error) && (
        <p role="alert" className="form-error">
          {ownerMissing ? 'Escolha o dono do veículo.' : error?.message}
        </p>
      )}

      <div className="form-actions">
        {editing &&
          (confirmingDelete ? (
            <span className="confirm">
              Apagar mesmo?
              <button
                type="button"
                className="button danger small"
                disabled={remove.isPending}
                onClick={() => vehicle && remove.mutate(vehicle.id, { onSuccess: onDone })}
              >
                Sim, apagar
              </button>
              <button type="button" className="button ghost small" onClick={() => setConfirmingDelete(false)}>
                Não
              </button>
            </span>
          ) : (
            <button type="button" className="button ghost danger-text" onClick={() => setConfirmingDelete(true)}>
              Apagar veículo
            </button>
          ))}
        <button type="submit" className="button primary" disabled={save.isPending}>
          {save.isPending ? 'Salvando…' : editing ? 'Salvar alterações' : 'Cadastrar veículo'}
        </button>
      </div>
    </form>
  )
}
