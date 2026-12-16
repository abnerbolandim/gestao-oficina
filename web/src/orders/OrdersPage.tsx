import { useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import type { ServiceOrderStatus } from '../api/types'
import { useAuth } from '../auth/context'
import { formatDateTime, formatMoney } from '../ui/money'
import { Modal } from '../ui/Modal'
import { EmptySearch } from '../ui/EmptySearch'
import { Pagination } from '../ui/Pagination'
import { useDebounced } from '../ui/useDebounced'
import { pageSize, useOrders } from './api'
import { NewOrderForm } from './NewOrderForm'
import { statusLabels } from './status'
import { StatusBadge } from './StatusBadge'
import { PageTitle } from '../layout/PageTitle'

const filters: (ServiceOrderStatus | null)[] = [null, 'Open', 'InProgress', 'Done', 'Cancelled']

export function OrdersPage() {
  const { session } = useAuth()
  const navigate = useNavigate()
  const canOpen = session?.role === 'atendente'
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState<ServiceOrderStatus | null>(null)
  const [page, setPage] = useState(1)
  const searchBox = useRef<HTMLInputElement>(null)
  const [opening, setOpening] = useState(false)
  const term = useDebounced(search.trim())
  const { data, isPending, isError, error, isFetching } = useOrders(term, status, page)

  function clearSearch() {
    setSearch('')
    setPage(1)
    searchBox.current?.focus()
  }

  return (
    <>
      <PageTitle text="Ordens de serviço" />
      <header className="page-header">
        <div>
          <h1>Ordens de serviço</h1>
          <p className="muted">Cada carro que entra vira uma OS.</p>
        </div>
        {canOpen && (
          <button type="button" className="button primary" onClick={() => setOpening(true)}>
            Nova OS
          </button>
        )}
      </header>

      <div className="toolbar wrap">
        <input
          ref={searchBox}
          type="search"
          className="search"
          placeholder="Buscar por #número, placa ou cliente"
          aria-label="Buscar ordens"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            setPage(1)
          }}
        />
        <div className="segmented" role="group" aria-label="Filtrar por situação">
          {filters.map((value) => (
            <button
              key={value ?? 'all'}
              type="button"
              aria-pressed={status === value}
              onClick={() => {
                setStatus(value)
                setPage(1)
              }}
            >
              {value ? statusLabels[value] : 'Todas'}
            </button>
          ))}
        </div>
        {isFetching && !isPending && <span className="muted small">Atualizando…</span>}
      </div>

      <section className="card" aria-busy={isPending}>
        {isPending ? (
          <p className="empty">Carregando ordens…</p>
        ) : isError ? (
          <p role="alert" className="empty form-error">
            {error.message}
          </p>
        ) : data.items.length === 0 ? (
          term ? (
          <EmptySearch message={`Nenhuma ordem encontrada para “${term}”.`} onClear={clearSearch} />
        ) : (
          <p className="empty">Nenhuma ordem por aqui.</p>
        )
        ) : (
          <table className="table cards">
            <thead>
              <tr>
                <th scope="col">OS</th>
                <th scope="col">Placa</th>
                <th scope="col">Cliente</th>
                <th scope="col">Situação</th>
                <th scope="col" className="num">
                  Total
                </th>
                <th scope="col">Aberta em</th>
              </tr>
            </thead>
            <tbody>
              {data.items.map((order) => (
                <tr key={order.id} className="clickable" onClick={() => navigate(`/ordens/${order.id}`)}>
                  <td className="strong">
                    <Link to={`/ordens/${order.id}`} onClick={(e) => e.stopPropagation()}>
                      #{order.number}
                    </Link>
                  </td>
                  <td data-label="Placa">
                    <span className="plate">{order.plate}</span>
                  </td>
                  <td data-label="Cliente">{order.customerName}</td>
                  <td data-label="Situação">
                    <StatusBadge status={order.status} />
                  </td>
                  <td className="num mono" data-label="Total">{formatMoney(order.total)}</td>
                  <td className="mono muted" data-label="Aberta em">{formatDateTime(order.createdAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
        {data && <Pagination page={data.page} pageSize={pageSize} total={data.total} onChange={setPage} />}
      </section>

      {opening && (
        <Modal title="Nova ordem de serviço" onClose={() => setOpening(false)}>
          <NewOrderForm onDone={(order) => navigate(`/ordens/${order.id}`)} />
        </Modal>
      )}
    </>
  )
}
