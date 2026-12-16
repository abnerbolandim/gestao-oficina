import { Link, useParams } from 'react-router'
import type { ServiceOrder, VehicleHistory } from '../api/types'
import { plural } from '../dashboard/format'
import { StatusBadge } from '../orders/StatusBadge'
import { formatDate, formatMoney } from '../ui/money'
import { useVehicleHistory } from './useVehicle'
import { PageTitle } from '../layout/PageTitle'

export function VehiclePage() {
  const { id = '' } = useParams()
  const { data, isPending, isError, error } = useVehicleHistory(id)

  if (isPending) return <p className="empty">Carregando histórico…</p>
  if (isError)
    return (
      <p role="alert" className="form-error">
        {error.message}
      </p>
    )
  return <History history={data} />
}

function History({ history }: { history: VehicleHistory }) {
  const { vehicle, orders } = history

  return (
    <>
      <Link to="/veiculos" className="back">
        ← Veículos
      </Link>
      <PageTitle text={`${vehicle.plate} · ${vehicle.brand} ${vehicle.model}`} />
      <header className="page-header">
        <div>
          <h1>
            <span className="plate">{vehicle.plate}</span> {vehicle.brand} {vehicle.model}
          </h1>
          <p className="muted">
            {vehicle.year} · de {vehicle.customerName}
          </p>
        </div>
      </header>

      <section className="stats stats-3" aria-label="Resumo do veículo">
        <div className="stat">
          <p className="label">Visitas</p>
          <p className="stat-value">{history.visits}</p>
          <p className="muted small">OS concluídas</p>
        </div>
        <div className="stat">
          <p className="label">Total gasto</p>
          <p className="stat-value">{formatMoney(history.totalSpent)}</p>
          <p className="muted small">somando as OS concluídas</p>
        </div>
        <div className="stat">
          <p className="label">Última visita</p>
          <p className="stat-value">{history.lastVisit ? formatDate(history.lastVisit) : '—'}</p>
          <p className="muted small">{history.lastVisit ? 'carro entregue' : 'nenhuma OS concluída ainda'}</p>
        </div>
      </section>

      <section className="section">
        <h2>Histórico</h2>
        {orders.length === 0 ? (
          <div className="card">
            <p className="empty small-empty">Este carro ainda não passou pela oficina.</p>
          </div>
        ) : (
          <>
            <p className="muted small history-count">{plural(orders.length, 'ordem de serviço', 'ordens de serviço')}, da mais nova para a mais antiga.</p>
            <ol className="history">
              {orders.map((order) => (
                <HistoryItem key={order.id} order={order} />
              ))}
            </ol>
          </>
        )}
      </section>
    </>
  )
}

function HistoryItem({ order }: { order: ServiceOrder }) {
  const when = order.finishedAt ?? order.createdAt
  const nothing = order.services.length === 0 && order.parts.length === 0

  return (
    <li className="card history-item">
      <div className="history-head">
        <Link to={`/ordens/${order.id}`} className="text-link strong">
          OS #{order.number}
        </Link>
        <StatusBadge status={order.status} />
        <span className="muted small">{formatDate(when)}</span>
        {order.status === 'Cancelled' ? (
          <span className="history-total mono is-void">
            <span className="visually-hidden">Não cobrado: </span>
            {formatMoney(order.total)}
          </span>
        ) : (
          <span className="history-total mono">{formatMoney(order.total)}</span>
        )}
      </div>
      <p className="history-complaint">{order.complaint}</p>
      {nothing ? (
        <p className="muted small">Nada lançado nesta OS.</p>
      ) : (
        <ul className="history-lines" aria-label={`Itens da OS #${order.number}`}>
          {order.services.map((item) => (
            <li key={item.id}>
              <span>{item.description}</span>
              <span className="mono">{formatMoney(item.price)}</span>
            </li>
          ))}
          {order.parts.map((item) => (
            <li key={item.id}>
              <span>
                {item.quantity}× {item.partName}
              </span>
              <span className="mono">{formatMoney(item.subtotal)}</span>
            </li>
          ))}
        </ul>
      )}
    </li>
  )
}
