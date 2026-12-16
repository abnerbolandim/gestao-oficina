type PaginationProps = {
  page: number
  pageSize: number
  total: number
  onChange: (page: number) => void
}

export function Pagination({ page, pageSize, total, onChange }: PaginationProps) {
  if (total === 0) return null
  const first = (page - 1) * pageSize + 1
  const last = Math.min(page * pageSize, total)
  const lastPage = Math.max(1, Math.ceil(total / pageSize))

  return (
    <nav className="pagination" aria-label="Paginação">
      <p className="muted">
        {first}–{last} de {total}
      </p>
      {lastPage > 1 && (
        <div className="pagination-buttons">
          <button type="button" className="button ghost small" disabled={page <= 1} onClick={() => onChange(page - 1)}>
            Anterior
          </button>
          <button
            type="button"
            className="button ghost small"
            disabled={page >= lastPage}
            onClick={() => onChange(page + 1)}
          >
            Próxima
          </button>
        </div>
      )}
    </nav>
  )
}
