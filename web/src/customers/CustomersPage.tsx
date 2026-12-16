import { useRef, useState } from 'react'
import type { Customer } from '../api/types'
import { useAuth } from '../auth/context'
import { formatCpf, formatPhone } from '../ui/format'
import { Modal } from '../ui/Modal'
import { EmptySearch } from '../ui/EmptySearch'
import { Pagination } from '../ui/Pagination'
import { useDebounced } from '../ui/useDebounced'
import { pageSize, useCustomers } from './api'
import { CustomerForm } from './CustomerForm'
import { PageTitle } from '../layout/PageTitle'

type Editing = { mode: 'new' } | { mode: 'edit'; customer: Customer } | null

export function CustomersPage() {
  const { session } = useAuth()
  const canEdit = session?.role === 'atendente'
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const searchBox = useRef<HTMLInputElement>(null)
  const [editing, setEditing] = useState<Editing>(null)
  const term = useDebounced(search.trim())
  const { data, isPending, isError, error, isFetching } = useCustomers(term, page)

  function clearSearch() {
    setSearch('')
    setPage(1)
    searchBox.current?.focus()
  }

  return (
    <>
      <PageTitle text="Clientes" />
      <header className="page-header">
        <div>
          <h1>Clientes</h1>
          <p className="muted">Quem traz o carro para a oficina.</p>
        </div>
        {canEdit && (
          <button type="button" className="button primary" onClick={() => setEditing({ mode: 'new' })}>
            Novo cliente
          </button>
        )}
      </header>

      <div className="toolbar">
        <input
          ref={searchBox}
          type="search"
          className="search"
          placeholder="Buscar por nome ou CPF"
          aria-label="Buscar clientes"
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
          <p className="empty">Carregando clientes…</p>
        ) : isError ? (
          <p role="alert" className="empty form-error">
            {error.message}
          </p>
        ) : data.items.length === 0 ? (
          term ? (
          <EmptySearch message={`Nenhum cliente encontrado para “${term}”.`} onClear={clearSearch} />
        ) : (
          <p className="empty">Nenhum cliente cadastrado ainda.</p>
        )
        ) : (
          <table className="table cards">
            <thead>
              <tr>
                <th scope="col">Nome</th>
                <th scope="col">CPF</th>
                <th scope="col">Telefone</th>
                <th scope="col">E-mail</th>
                {canEdit && (
                  <th scope="col">
                    <span className="visually-hidden">Ações</span>
                  </th>
                )}
              </tr>
            </thead>
            <tbody>
              {data.items.map((customer) => (
                <tr key={customer.id}>
                  <td className="strong">{customer.name}</td>
                  <td className="mono" data-label="CPF">{formatCpf(customer.cpf)}</td>
                  <td className="mono" data-label="Telefone">{formatPhone(customer.phone)}</td>
                  <td data-label="E-mail">{customer.email ?? <span className="muted">—</span>}</td>
                  {canEdit && (
                    <td className="actions">
                      <button
                        type="button"
                        className="button ghost small"
                        aria-label={`Editar ${customer.name}`}
                        onClick={() => setEditing({ mode: 'edit', customer })}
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
        <Modal title={editing.mode === 'new' ? 'Novo cliente' : 'Editar cliente'} onClose={() => setEditing(null)}>
          <CustomerForm
            customer={editing.mode === 'edit' ? editing.customer : undefined}
            onDone={() => setEditing(null)}
          />
        </Modal>
      )}
    </>
  )
}
