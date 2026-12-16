import { useRef, useState } from 'react'
import type { Part } from '../api/types'
import { useAuth } from '../auth/context'
import { Modal } from '../ui/Modal'
import { formatMoney } from '../ui/money'
import { EmptySearch } from '../ui/EmptySearch'
import { Pagination } from '../ui/Pagination'
import { useDebounced } from '../ui/useDebounced'
import { lowStockLimit, pageSize, useParts } from './api'
import { PartForm } from './PartForm'
import { RestockForm } from './RestockForm'
import { PageTitle } from '../layout/PageTitle'

type Editing = { mode: 'new' } | { mode: 'edit'; part: Part } | { mode: 'restock'; part: Part } | null

const titles = { new: 'Nova peça', edit: 'Editar peça', restock: 'Repor estoque' }

export function PartsPage() {
  const { session } = useAuth()
  const canEdit = session?.role === 'atendente'
  const [search, setSearch] = useState('')
  const [lowStock, setLowStock] = useState(false)
  const [page, setPage] = useState(1)
  const searchBox = useRef<HTMLInputElement>(null)
  const [editing, setEditing] = useState<Editing>(null)
  const term = useDebounced(search.trim())
  const { data, isPending, isError, error, isFetching } = useParts(term, page, lowStock)

  function clearSearch() {
    setSearch('')
    setPage(1)
    searchBox.current?.focus()
  }

  return (
    <>
      <PageTitle text="Estoque de peças" />
      <header className="page-header">
        <div>
          <h1>Estoque de peças</h1>
          <p className="muted">O que tem na prateleira e quanto custa.</p>
        </div>
        {canEdit && (
          <button type="button" className="button primary" onClick={() => setEditing({ mode: 'new' })}>
            Nova peça
          </button>
        )}
      </header>

      <div className="toolbar wrap">
        <input
          ref={searchBox}
          type="search"
          className="search"
          placeholder="Buscar por nome ou código"
          aria-label="Buscar peças"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            setPage(1)
          }}
        />
        <div className="segmented" role="group" aria-label="Filtrar estoque">
          {[false, true].map((value) => (
            <button
              key={String(value)}
              type="button"
              aria-pressed={lowStock === value}
              onClick={() => {
                setLowStock(value)
                setPage(1)
              }}
            >
              {value ? 'Estoque baixo' : 'Todas'}
            </button>
          ))}
        </div>
        {isFetching && !isPending && <span className="muted small">Atualizando…</span>}
      </div>

      <section className="card" aria-busy={isPending}>
        {isPending ? (
          <p className="empty">Carregando peças…</p>
        ) : isError ? (
          <p role="alert" className="empty form-error">
            {error.message}
          </p>
        ) : data.items.length === 0 ? (
          term ? (
          <EmptySearch message={`Nenhuma peça encontrada para “${term}”.`} onClear={clearSearch} />
        ) : (
          <p className="empty">{lowStock ? 'Nenhuma peça acabando. Tudo em dia!' : 'Nenhuma peça cadastrada ainda.'}</p>
        )
        ) : (
          <table className="table cards">
            <thead>
              <tr>
                <th scope="col">Peça</th>
                <th scope="col">Código</th>
                <th scope="col" className="num">
                  Preço
                </th>
                <th scope="col" className="num">
                  Estoque
                </th>
                {canEdit && (
                  <th scope="col">
                    <span className="visually-hidden">Ações</span>
                  </th>
                )}
              </tr>
            </thead>
            <tbody>
              {data.items.map((part) => (
                <tr key={part.id}>
                  <td className="strong">{part.name}</td>
                  <td className="mono" data-label="Código">{part.sku}</td>
                  <td className="num" data-label="Preço">{formatMoney(part.price)}</td>
                  <td className="num" data-label="Estoque">
                    {part.stock <= lowStockLimit && (
                      <span className={`badge ${part.stock === 0 ? 'badge-empty' : 'badge-low'}`}>
                        {part.stock === 0 ? 'Acabou' : 'Baixo'}
                      </span>
                    )}{' '}
                    <span className="mono">{part.stock}</span>
                  </td>
                  {canEdit && (
                    <td className="actions">
                      <button
                        type="button"
                        className="button ghost small"
                        aria-label={`Repor ${part.name}`}
                        onClick={() => setEditing({ mode: 'restock', part })}
                      >
                        Repor
                      </button>
                      <button
                        type="button"
                        className="button ghost small"
                        aria-label={`Editar ${part.name}`}
                        onClick={() => setEditing({ mode: 'edit', part })}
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
        <Modal title={titles[editing.mode]} onClose={() => setEditing(null)}>
          {editing.mode === 'restock' ? (
            <RestockForm part={editing.part} onDone={() => setEditing(null)} />
          ) : (
            <PartForm part={editing.mode === 'edit' ? editing.part : undefined} onDone={() => setEditing(null)} />
          )}
        </Modal>
      )}
    </>
  )
}
