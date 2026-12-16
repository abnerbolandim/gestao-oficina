import { formatDateTime } from '../ui/money'
import { useOrderActivity } from './api'

export function OrderActivity({ orderId }: { orderId: string }) {
  const { data, isPending, isError } = useOrderActivity(orderId)

  return (
    <section className="section" aria-labelledby="activity-title">
      <h2 id="activity-title">Histórico</h2>
      <div className="card">
        {isPending ? (
          <p className="empty small-empty">Carregando histórico…</p>
        ) : isError ? (
          <p className="empty small-empty">Não foi possível carregar o histórico agora.</p>
        ) : data.length === 0 ? (
          <p className="empty small-empty">Nada registrado ainda.</p>
        ) : (
          <ol className="activity">
            {data.map((entry, index) => (
              <li key={`${entry.at}-${index}`}>
                <time className="mono muted small" dateTime={entry.at}>
                  {formatDateTime(entry.at)}
                </time>
                <span>
                  <strong>{entry.userName}</strong> · {entry.description}
                </span>
              </li>
            ))}
          </ol>
        )}
      </div>
    </section>
  )
}
