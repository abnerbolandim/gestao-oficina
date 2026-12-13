import { useState, type FormEvent } from 'react'
import type { Customer } from '../api/types'
import { formatCpf, formatPhone, onlyDigits } from '../ui/format'
import { useDeleteCustomer, useSaveCustomer } from './api'

type CustomerFormProps = {
  customer?: Customer
  onDone: () => void
}

export function CustomerForm({ customer, onDone }: CustomerFormProps) {
  const [name, setName] = useState(customer?.name ?? '')
  const [cpf, setCpf] = useState(formatCpf(customer?.cpf ?? ''))
  const [phone, setPhone] = useState(formatPhone(customer?.phone ?? ''))
  const [email, setEmail] = useState(customer?.email ?? '')
  const [confirmingDelete, setConfirmingDelete] = useState(false)
  const save = useSaveCustomer()
  const remove = useDeleteCustomer()
  const editing = Boolean(customer)
  const error = save.error ?? remove.error

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    save.mutate(
      {
        id: customer?.id,
        input: {
          name: name.trim(),
          cpf: onlyDigits(cpf),
          phone: onlyDigits(phone),
          email: email.trim() || null,
        },
      },
      { onSuccess: onDone },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="stack">
      <label className="field">
        <span>Nome completo</span>
        <input required autoFocus value={name} onChange={(e) => setName(e.target.value)} autoComplete="off" />
      </label>
      <div className="row">
        <label className="field">
          <span>CPF</span>
          <input
            required
            inputMode="numeric"
            placeholder="000.000.000-00"
            disabled={editing}
            value={cpf}
            onChange={(e) => setCpf(formatCpf(e.target.value))}
          />
        </label>
        <label className="field">
          <span>Telefone</span>
          <input
            required
            type="tel"
            placeholder="(19) 99999-9999"
            value={phone}
            onChange={(e) => setPhone(formatPhone(e.target.value))}
          />
        </label>
      </div>
      <label className="field">
        <span>
          E-mail <small className="muted">(opcional, para receber o recibo)</small>
        </span>
        <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} autoComplete="off" />
      </label>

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
                onClick={() => customer && remove.mutate(customer.id, { onSuccess: onDone })}
              >
                Sim, apagar
              </button>
              <button type="button" className="button ghost small" onClick={() => setConfirmingDelete(false)}>
                Não
              </button>
            </span>
          ) : (
            <button type="button" className="button ghost danger-text" onClick={() => setConfirmingDelete(true)}>
              Apagar cliente
            </button>
          ))}
        <button type="submit" className="button primary" disabled={save.isPending}>
          {save.isPending ? 'Salvando…' : editing ? 'Salvar alterações' : 'Cadastrar cliente'}
        </button>
      </div>
    </form>
  )
}
