import { useState } from 'react'
import type { Vehicle } from '../api/types'
import { useDebounced } from '../ui/useDebounced'
import { useVehicles } from './api'

type VehiclePickerProps = {
  value: Vehicle | null
  onChange: (vehicle: Vehicle | null) => void
}

export function VehiclePicker({ value, onChange }: VehiclePickerProps) {
  const [search, setSearch] = useState('')
  const term = useDebounced(search.trim())
  const { data, isFetching } = useVehicles(term, 1)

  if (value) {
    return (
      <div className="field">
        <span>Veículo</span>
        <div className="picked">
          <span>
            <span className="plate">{value.plate}</span> <strong>{value.brand} {value.model}</strong>{' '}
            <span className="muted">· {value.customerName}</span>
          </span>
          <button type="button" className="button ghost small" onClick={() => onChange(null)}>
            Trocar
          </button>
        </div>
      </div>
    )
  }

  const options = data?.items.slice(0, 5) ?? []

  return (
    <div className="field">
      <label htmlFor="vehicle-search">Veículo</label>
      <input
        id="vehicle-search"
        type="search"
        placeholder="Buscar por placa, modelo ou dono"
        autoComplete="off"
        value={search}
        onChange={(e) => setSearch(e.target.value)}
      />
      <ul className="options" aria-label="Veículos encontrados" aria-busy={isFetching}>
        {options.map((vehicle) => (
          <li key={vehicle.id}>
            <button type="button" onClick={() => onChange(vehicle)}>
              <span>
                <span className="plate">{vehicle.plate}</span> {vehicle.brand} {vehicle.model}
              </span>
              <span className="muted small">{vehicle.customerName}</span>
            </button>
          </li>
        ))}
        {!isFetching && options.length === 0 && <li className="muted small">Nenhum veículo encontrado.</li>}
      </ul>
    </div>
  )
}
