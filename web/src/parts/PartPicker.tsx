import { useState } from 'react'
import type { Part } from '../api/types'
import { formatMoney } from '../ui/money'
import { useDebounced } from '../ui/useDebounced'
import { useParts } from './api'

type PartPickerProps = {
  value: Part | null
  onChange: (part: Part | null) => void
}

export function PartPicker({ value, onChange }: PartPickerProps) {
  const [search, setSearch] = useState('')
  const term = useDebounced(search.trim())
  const { data, isFetching } = useParts(term, 1)

  if (value) {
    return (
      <div className="field">
        <span>Peça</span>
        <div className="picked">
          <span>
            <strong>{value.name}</strong> <span className="muted small">· {value.stock} em estoque</span>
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
      <label htmlFor="part-search">Peça</label>
      <input
        id="part-search"
        type="search"
        placeholder="Buscar peça por nome ou código"
        autoComplete="off"
        value={search}
        onChange={(e) => setSearch(e.target.value)}
      />
      <ul className="options" aria-label="Peças encontradas" aria-busy={isFetching}>
        {options.map((part) => (
          <li key={part.id}>
            <button type="button" disabled={part.stock === 0} onClick={() => onChange(part)}>
              <span>
                {part.name} <span className="muted small">{part.sku}</span>
              </span>
              <span className="muted small">
                {formatMoney(part.price)} · {part.stock === 0 ? 'sem estoque' : `${part.stock} em estoque`}
              </span>
            </button>
          </li>
        ))}
        {!isFetching && options.length === 0 && <li className="muted small">Nenhuma peça encontrada.</li>}
      </ul>
    </div>
  )
}
