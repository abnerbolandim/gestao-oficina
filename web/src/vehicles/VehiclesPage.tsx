import { useRef, useState } from 'react'
import { Link } from 'react-router'
import type { Vehicle } from '../api/types'
import { useAuth } from '../auth/context'
import { Modal } from '../ui/Modal'
import { EmptySearch } from '../ui/EmptySearch'
import { Pagination } from '../ui/Pagination'
import { useDebounced } from '../ui/useDebounced'
import { pageSize, useVehicles } from './api'
import { VehicleForm } from './VehicleForm'
import { PageTitle } from '../layout/PageTitle'

type Editing = { mode: 'new' } | { mode: 'edit'; vehicle: Vehicle } | null

export function VehiclesPage() {
  const { session } = useAuth()
  const canEdit = session?.role === 'atendente'
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const searchBox = useRef<HTMLInputElement>(null)
  const [editing, setEditing] = useState<Editing>(null)
  const term = useDebounced(search.trim())
  const { data, isPending, isError, error, isFetching } = useVehicles(term, page)

  function clearSearch() {
    setSearch('')
    setPage(1)
    searchBox.current?.focus()
  }

  return (
    <>
      <PageTitle text="Veículos" />
      <header className="page-header">
        <div>
          <h1>Veículos</h1>
          <p className="muted">Os carros que passam pela oficina.</p>
        </div>
        {canEdit && (
          <button type="button" className="button primary" onClick={() => setEditing({ mode: 'new' })}>
            Novo veículo
          </button>
        )}
      </header>

      <div className="toolbar">
        <input
          ref={searchBox}
          type="search"
          className="search"
          placeholder="Buscar por placa, modelo ou dono"
          aria-label="Buscar veículos"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            setPage(1)
          }}
        />
        {isFetching && !isPending && <span className="muted small">Atualizando…</span>}
      </div>

      <section className="card" aria-busy={isPending}>
        {isPending ? (
          <p className="empty">Carregando veículos…</p>
        ) : isError ? (
          <p role="alert" className="empty form-error">
            {error.message}
          </p>
        ) : data.items.length === 0 ? (
          term ? (
          <EmptySearch message={`Nenhum veículo encontrado para “${term}”.`} onClear={clearSearch} />
        ) : (
          <p className="empty">Nenhum veículo cadastrado ainda.</p>
        )
        ) : (
          <table className="table cards">
            <thead>
              <tr>
                <th scope="col">Placa</th>
                <th scope="col">Veículo</th>
                <th scope="col">Ano</th>
                <th scope="col">Dono</th>
                {canEdit && (
                  <th scope="col">
                    <span className="visually-hidden">Ações</span>
                  </th>
                )}
              </tr>
            </thead>
            <tbody>
              {data.items.map((vehicle) => (
                <tr key={vehicle.id}>
                  <td>
                    <Link to={`/veiculos/${vehicle.id}`} className="plate plate-link" aria-label={`Histórico de ${vehicle.plate}`}>
                      {vehicle.plate}
                    </Link>
                  </td>
                  <td className="strong" data-label="Veículo">
                    {vehicle.brand} {vehicle.model}
                  </td>
                  <td className="mono" data-label="Ano">{vehicle.year}</td>
                  <td data-label="Dono">{vehicle.customerName}</td>
                  {canEdit && (
                    <td className="actions">
                      <button
                        type="button"
                        className="button ghost small"
                        aria-label={`Editar ${vehicle.plate}`}
                        onClick={() => setEditing({ mode: 'edit', vehicle })}
                      >
                        Editar
                      </button>
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        )}
        {data && <Pagination page={data.page} pageSize={pageSize} total={data.total} onChange={setPage} />}
      </section>

      {editing && (
        <Modal title={editing.mode === 'new' ? 'Novo veículo' : 'Editar veículo'} onClose={() => setEditing(null)}>
          <VehicleForm vehicle={editing.mode === 'edit' ? editing.vehicle : undefined} onDone={() => setEditing(null)} />
        </Modal>
      )}
    </>
  )
}
