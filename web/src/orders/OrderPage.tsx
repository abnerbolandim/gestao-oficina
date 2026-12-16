import { useState } from 'react'
import { Link, useParams } from 'react-router'
import type { Part, ServiceOrder } from '../api/types'
import { useAuth } from '../auth/context'
import { useFormErrors } from '../ui/useFormErrors'
import { PartPicker } from '../parts/PartPicker'
import { formatDateTime, formatMoney } from '../ui/money'
import { useVehicle } from '../vehicles/useVehicle'
import { useChangeOrder, useOrder, type OrderChange } from './api'
import { OrderActivity } from './OrderActivity'
import { StatusBadge } from './StatusBadge'
import { PageTitle } from '../layout/PageTitle'

export function OrderPage() {
  const { id = '' } = useParams()
  const { data: order, isPending, isError, error } = useOrder(id)

  if (isPending) return <p className="empty">Carregando ordem…</p>
  if (isError)
    return (
      <p role="alert" className="form-error">
        {error.message}
      </p>
    )
  return <OrderDetail order={order} />
}

function OrderDetail({ order }: { order: ServiceOrder }) {
  const { session } = useAuth()
  const { data: vehicle } = useVehicle(order.vehicleId)
  const change = useChangeOrder(order.id)
  const [confirming, setConfirming] = useState<'complete' | 'cancel' | null>(null)
  const isMechanic = session?.role === 'mecanico'
  const isDesk = session?.role === 'atendente'
  const editable = order.status === 'Open' || order.status === 'InProgress'
  const canWork = isMechanic && editable

  function run(next: OrderChange, after?: () => void) {
    setConfirming(null)
    change.mutate(next, { onSuccess: after })
  }

  return (
    <>
      <Link to="/ordens" className="back">
        ← Ordens de serviço
      </Link>
      <PageTitle text={`OS #${order.number}`} />
      <header className="page-header">
        <div>
          <h1>
            OS #{order.number} <StatusBadge status={order.status} />
          </h1>
          <p className="muted">Aberta em {formatDateTime(order.createdAt)}</p>
        </div>
        <div className="header-actions">
          {confirming ? (
            <span className="confirm-box">
              {confirming === 'complete'
                ? 'Concluir envia o recibo por e-mail ao cliente. Confirmar?'
                : 'Cancelar devolve as peças ao estoque. Confirmar?'}
              <button
                type="button"
                className={`button small ${confirming === 'cancel' ? 'danger' : 'primary'}`}
                onClick={() => run({ kind: confirming })}
              >
                Sim
              </button>
              <button type="button" className="button ghost small" onClick={() => setConfirming(null)}>
                Não
              </button>
            </span>
          ) : (
            <>
              {isDesk && editable && (
                <button type="button" className="button ghost danger-text" onClick={() => setConfirming('cancel')}>
                  Cancelar OS
                </button>
              )}
              {isMechanic && order.status === 'Open' && (
                <button
                  type="button"
                  className="button primary"
                  disabled={change.isPending}
                  onClick={() => run({ kind: 'start' })}
                >
                  Iniciar serviço
                </button>
              )}
              {isMechanic && order.status === 'InProgress' && (
                <button
                  type="button"
                  className="button primary"
                  disabled={change.isPending}
                  onClick={() => setConfirming('complete')}
                >
                  Concluir OS
                </button>
              )}
            </>
          )}
        </div>
      </header>

      {change.error && (
        <p role="alert" className="form-error spaced">
          {change.error.message}
        </p>
      )}

      <section className="card info-grid">
        <div>
          <p className="label">Veículo</p>
          {vehicle ? (
            <>
              <p>
                <span className="plate">{vehicle.plate}</span>{' '}
                <strong>
                  {vehicle.brand} {vehicle.model}
                </strong>{' '}
                <span className="muted">{vehicle.year}</span>
              </p>
              <Link to={`/veiculos/${vehicle.id}`} className="small text-link">
                Ver histórico do carro
              </Link>
            </>
          ) : (
            <p className="muted">…</p>
          )}
        </div>
        <div>
          <p className="label">Cliente</p>
          <p>{vehicle?.customerName ?? '…'}</p>
        </div>
        {order.startedAt && (
          <div>
            <p className="label">Iniciada em</p>
            <p className="mono">{formatDateTime(order.startedAt)}</p>
          </div>
        )}
        {order.finishedAt && (
          <div>
            <p className="label">{order.status === 'Done' ? 'Concluída em' : 'Encerrada em'}</p>
            <p className="mono">{formatDateTime(order.finishedAt)}</p>
          </div>
        )}
        <div className="wide">
          <p className="label">Relato do cliente</p>
          <p>{order.complaint}</p>
        </div>
      </section>

      <section className="section">
        <h2>Serviços</h2>
        <div className="card">
          {order.services.length === 0 ? (
            <p className="empty small-empty">Nenhum serviço lançado.</p>
          ) : (
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">Descrição</th>
                  <th scope="col" className="num">
                    Valor
                  </th>
                  {canWork && (
                    <th scope="col">
                      <span className="visually-hidden">Ações</span>
                    </th>
                  )}
                </tr>
              </thead>
              <tbody>
                {order.services.map((item) => (
                  <tr key={item.id}>
                    <td>{item.description}</td>
                    <td className="num mono">{formatMoney(item.price)}</td>
                    {canWork && (
                      <td className="actions">
                        <button
                          type="button"
                          className="button ghost small danger-text"
                          aria-label={`Remover ${item.description}`}
                          disabled={change.isPending}
                          onClick={() => run({ kind: 'removeService', itemId: item.id })}
                        >
                          Remover
                        </button>
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          )}
          {canWork && <AddService pending={change.isPending} onAdd={run} />}
        </div>
      </section>

      <section className="section">
        <h2>Peças</h2>
        <div className="card">
          {order.parts.length === 0 ? (
            <p className="empty small-empty">Nenhuma peça usada.</p>
          ) : (
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">Peça</th>
                  <th scope="col" className="num">
                    Qtd.
                  </th>
                  <th scope="col" className="num">
                    Unitário
                  </th>
                  <th scope="col" className="num">
                    Subtotal
                  </th>
                  {canWork && (
                    <th scope="col">
                      <span className="visually-hidden">Ações</span>
                    </th>
                  )}
                </tr>
              </thead>
              <tbody>
                {order.parts.map((item) => (
                  <tr key={item.id}>
                    <td>{item.partName}</td>
                    <td className="num mono">{item.quantity}</td>
                    <td className="num mono">{formatMoney(item.unitPrice)}</td>
                    <td className="num mono">{formatMoney(item.subtotal)}</td>
                    {canWork && (
                      <td className="actions">
                        <button
                          type="button"
                          className="button ghost small danger-text"
                          aria-label={`Remover ${item.partName}`}
                          disabled={change.isPending}
                          onClick={() => run({ kind: 'removePart', itemId: item.id })}
                        >
                          Remover
                        </button>
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          )}
          {canWork && <AddPart pending={change.isPending} onAdd={run} />}
        </div>
      </section>

      <p className="grand-total">
        Total <strong>{formatMoney(order.total)}</strong>
      </p>

      <OrderActivity orderId={order.id} />
    </>
  )
}

type AddProps = { pending: boolean; onAdd: (change: OrderChange, after: () => void) => void }

function AddService({ pending, onAdd }: AddProps) {
  const [description, setDescription] = useState('')
  const [price, setPrice] = useState('')
  const check = useFormErrors(handleSubmit)

  function handleSubmit() {
    onAdd({ kind: 'addService', description: description.trim(), price: Number(price) }, () => {
      setDescription('')
      setPrice('')
    })
  }

  return (
    <form {...check.form} className="add-row" aria-label="Lançar serviço">
      <label className="field grow">
        <span>Serviço</span>
        <input
          {...check.field('description')}
          required
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          placeholder="Ex.: Troca de óleo"
        />
        {check.error('description')}
      </label>
      <label className="field">
        <span>Valor (R$)</span>
        <input
          {...check.field('price')}
          required
          type="number"
          min="0.01"
          step="0.01"
          inputMode="decimal"
          value={price}
          onChange={(e) => setPrice(e.target.value)}
        />
        {check.error('price')}
      </label>
      <button type="submit" className="button ghost" disabled={pending}>
        Lançar serviço
      </button>
    </form>
  )
}

function AddPart({ pending, onAdd }: AddProps) {
  const [part, setPart] = useState<Part | null>(null)
  const [quantity, setQuantity] = useState('1')
  const check = useFormErrors(handleSubmit)

  function handleSubmit() {
    if (!part) return
    onAdd({ kind: 'addPart', partId: part.id, quantity: Number(quantity) }, () => {
      setPart(null)
      setQuantity('1')
    })
  }

  return (
    <form {...check.form} className="add-row" aria-label="Usar peça">
      <div className="grow">
        <PartPicker value={part} onChange={setPart} />
      </div>
      <label className="field">
        <span>Quantidade</span>
        <input
          {...check.field('quantity')}
          required
          type="number"
          min="1"
          max={part?.stock}
          step="1"
          inputMode="numeric"
          value={quantity}
          onChange={(e) => setQuantity(e.target.value)}
        />
        {check.error('quantity')}
      </label>
      <button type="submit" className="button ghost" disabled={pending || !part}>
        Usar peça
      </button>
    </form>
  )
}
