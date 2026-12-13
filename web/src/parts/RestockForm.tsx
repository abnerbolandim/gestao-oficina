import { useState, type FormEvent } from 'react'
import type { Part } from '../api/types'
import { useRestockPart } from './api'

type RestockFormProps = {
  part: Part
  onDone: () => void
}

export function RestockForm({ part, onDone }: RestockFormProps) {
  const [quantity, setQuantity] = useState('')
  const restock = useRestockPart()
  const amount = Number(quantity)

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    restock.mutate({ id: part.id, quantity: amount }, { onSuccess: onDone })
  }

  return (
    <form onSubmit={handleSubmit} className="stack">
      <p>
        <span className="strong">{part.name}</span>{' '}
        <span className="muted">
          · hoje tem {part.stock} {part.stock === 1 ? 'unidade' : 'unidades'}
        </span>
      </p>
      <label className="field">
        <span>Quantas chegaram?</span>
        <input
          required
          autoFocus
          type="number"
          min="1"
          step="1"
          value={quantity}
          onChange={(e) => setQuantity(e.target.value)}
        />
      </label>
      {amount > 0 && <p className="muted small">Vai ficar com {part.stock + amount}.</p>}

      {restock.error && (
        <p role="alert" className="form-error">
          {restock.error.message}
        </p>
      )}

      <div className="form-actions">
        <button type="submit" className="button primary" disabled={restock.isPending}>
          {restock.isPending ? 'Salvando…' : 'Repor estoque'}
        </button>
      </div>
    </form>
  )
}
