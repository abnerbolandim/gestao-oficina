type EmptySearchProps = {
  message: string
  onClear: () => void
}

export function EmptySearch({ message, onClear }: EmptySearchProps) {
  return (
    <div className="empty">
      <p>{message}</p>
      <button type="button" className="button ghost small" onClick={onClear}>
        Limpar busca
      </button>
    </div>
  )
}
