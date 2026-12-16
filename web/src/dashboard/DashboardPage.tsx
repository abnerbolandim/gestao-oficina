import { Link } from 'react-router'
import { useAuth } from '../auth/context'
import { StatusBadge } from '../orders/StatusBadge'
import { formatDateTime, formatMoney } from '../ui/money'
import { useDashboard } from './api'
import { plural } from './format'
import { WeeklyChart } from './WeeklyChart'
import { PageTitle } from '../layout/PageTitle'

export function DashboardPage() {
  const { session } = useAuth()
  const { data, isPending, isError, error } = useDashboard()
  const firstName = session?.name.split(' ')[0]

  return (
    <>
      <PageTitle text="Resumo" />
      <header className="page-header">
        <div>
          <h1>Resumo</h1>
          <p className="muted">Olá, {firstName}. Assim está a oficina hoje.</p>
        </div>
      </header>

      {isPending ? (
        <section className="card" aria-busy="true">
          <p className="empty">Carregando resumo…</p>
        </section>
      ) : isError ? (
        <section className="card">
          <p role="alert" className="empty form-error">
            {error.message}
          </p>
        </section>
      ) : (
        <>
          <section className="stats" aria-label="Números do mês">
            <div className="stat">
              <p className="label">Faturamento do mês</p>
              <p className="stat-value money">{formatMoney(data.revenueThisMonth)}</p>
              <p className="muted small">Mês passado: <span className="money">{formatMoney(data.revenueLastMonth)}</span></p>
            </div>
            <div className="stat">
              <p className="label">OS concluídas no mês</p>
              <p className="stat-value">{data.doneThisMonth}</p>
              <p className="muted small">carros entregues</p>
            </div>
            <div className="stat">
              <p className="label">Ticket médio</p>
              <p className="stat-value money">{formatMoney(data.averageTicket)}</p>
              <p className="muted small">por OS concluída</p>
            </div>
            <div className="stat">
              <p className="label">Na oficina agora</p>
              <p className="stat-value">{data.open + data.inProgress}</p>
              <p className="muted small">
                {plural(data.open, 'aberta', 'abertas')} · {data.inProgress} em andamento
              </p>
            </div>
          </section>

          <section className="card section-card">
            <h2>Faturamento por semana</h2>
            <p className="muted small">OS concluídas nas últimas {data.weeks.length} semanas.</p>
            <WeeklyChart weeks={data.weeks} />
          </section>

          <div className="dash-grid">
            <section className="card section-card">
              <h2>Esperando há mais tempo</h2>
              {data.waiting.length === 0 ? (
                <p className="small-empty">Nenhum carro esperando. Oficina em dia!</p>
              ) : (
                <ul className="dash-list">
                  {data.waiting.map((order) => (
                    <li key={order.id}>
                      <Link to={`/ordens/${order.id}`} className="dash-row">
                        <span className="strong">#{order.number}</span>
                        <span className="plate">{order.plate}</span>
                        <span className="dash-grow">
                          {order.customerName}
                          <span className="muted small"> · desde {formatDateTime(order.createdAt)}</span>
                        </span>
                        <StatusBadge status={order.status} />
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </section>

            <section className="card section-card">
              <h2>Peças acabando</h2>
              {data.lowStock.length === 0 ? (
                <p className="small-empty">Estoque em dia.</p>
              ) : (
                <ul className="dash-list">
                  {data.lowStock.map((part) => (
                    <li key={part.id} className="dash-row">
                      <span className="dash-grow strong">{part.name}</span>
                      <span className={`badge ${part.stock === 0 ? 'badge-empty' : 'badge-low'}`}>
                        {part.stock === 0 ? 'Acabou' : plural(part.stock, 'restante', 'restantes')}
                      </span>
                    </li>
                  ))}
                </ul>
              )}
              <Link to="/pecas" className="dash-more">
                Ver estoque
              </Link>
            </section>
          </div>
        </>
      )}
    </>
  )
}
