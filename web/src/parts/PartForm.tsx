import { useState } from 'react'
import type { Part } from '../api/types'
import { useFormErrors } from '../ui/useFormErrors'
import { useDeletePart, useSavePart } from './api'

type PartFormProps = {
  part?: Part
  onDone: () => void
}

export function PartForm({ part, onDone }: PartFormProps) {
  const [name, setName] = useState(part?.name ?? '')
  const [sku, setSku] = useState(part?.sku ?? '')
  const [price, setPrice] = useState(part ? String(part.price) : '')
  const [stock, setStock] = useState(part ? String(part.stock) : '0')
  const [confirmingDelete, setConfirmingDelete] = useState(false)
  const save = useSavePart()
  const remove = useDeletePart()
  const editing = Boolean(part)
  const error = save.error ?? remove.error
  const check = useFormErrors(handleSubmit)

  function handleSubmit() {
    save.mutate(
      {
        id: part?.id,
        input: { name: name.trim(), sku: sku.trim(), price: Number(price), stock: Number(stock) },
      },
      { onSuccess: onDone },
    )
  }

  return (
    <form {...check.form} className="stack">
      <label className="field">
        <span>Nome da peça</span>
        <input
          {...check.field('name')}
          required
          autoFocus
          value={name}
          onChange={(e) => setName(e.target.value)}
          autoComplete="off"
        />
        {check.error('name')}
      </label>
      <label className="field">
        <span>Código</span>
        <input
          {...check.field('sku')}
          required
          className="mono"
          maxLength={30}
          pattern="[A-Za-z0-9][A-Za-z0-9._\-]*"
          title="Use só letras, números, hífen e ponto."
          disabled={editing}
          value={sku}
          onChange={(e) => setSku(e.target.value.toUpperCase())}
          autoComplete="off"
        />
        {check.error('sku')}
      </label>
      <div className="row">
        <label className="field">
          <span>Preço (R$)</span>
          <input
            {...check.field('price')}
            required
            type="number"
            min="0"
            step="0.01"
            inputMode="decimal"
            value={price}
            onChange={(e) => setPrice(e.target.value)}
          />
          {check.error('price')}
        </label>
        <label className="field">
          <span>Estoque inicial</span>
          <input
            {...check.field('stock')}
            required
            type="number"
            min="0"
            step="1"
            disabled={editing}
            value={stock}
            onChange={(e) => setStock(e.target.value)}
          />
          {check.error('stock')}
        </label>
      </div>
      {editing && <p className="muted small">Para mudar o estoque, use o botão Repor na lista.</p>}

      {error && (
        <p role="alert" className="form-error">
          {error.message}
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
                onClick={() => part && remove.mutate(part.id, { onSuccess: onDone })}
              >
                Sim, apagar
              </button>
              <button type="button" className="button ghost small" onClick={() => setConfirmingDelete(false)}>
                Não
              </button>
            </span>
          ) : (
            <button type="button" className="button ghost danger-text" onClick={() => setConfirmingDelete(true)}>
              Apagar peça
            </button>
          ))}
        <button type="submit" className="button primary" disabled={save.isPending}>
          {save.isPending ? 'Salvando…' : editing ? 'Salvar alterações' : 'Cadastrar peça'}
        </button>
      </div>
    </form>
  )
}
