import { useState } from 'react'
import { formatCpf } from '../ui/format'
import { useDebounced } from '../ui/useDebounced'
import { useCustomers } from './api'

export type PickedCustomer = { id: string; name: string }

type CustomerPickerProps = {
  value: PickedCustomer | null
  onChange: (customer: PickedCustomer | null) => void
}

export function CustomerPicker({ value, onChange }: CustomerPickerProps) {
  const [search, setSearch] = useState('')
  const term = useDebounced(search.trim())
  const { data, isFetching } = useCustomers(term, 1)

  if (value) {
    return (
      <div className="field">
        <span>Dono</span>
        <div className="picked">
          <strong>{value.name}</strong>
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
      <label htmlFor="customer-search">Dono</label>
      <input
        id="customer-search"
        type="search"
        placeholder="Buscar cliente por nome ou CPF"
        autoComplete="off"
        value={search}
        onChange={(e) => setSearch(e.target.value)}
      />
      <ul className="options" aria-label="Clientes encontrados" aria-busy={isFetching}>
        {options.map((customer) => (
          <li key={customer.id}>
            <button type="button" onClick={() => onChange({ id: customer.id, name: customer.name })}>
              <span>{customer.name}</span>
              <span className="muted small mono">{formatCpf(customer.cpf)}</span>
            </button>
          </li>
        ))}
        {!isFetching && options.length === 0 && <li className="muted small">Nenhum cliente encontrado.</li>}
      </ul>
    </div>
  )
}
