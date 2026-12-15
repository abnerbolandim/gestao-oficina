import { useState, type CSSProperties } from 'react'
import type { WeeklyRevenue } from '../api/types'
import { formatMoney } from '../ui/money'
import { formatWeek, plural } from './format'

type WeeklyChartProps = {
  weeks: WeeklyRevenue[]
}

export function WeeklyChart({ weeks }: WeeklyChartProps) {
  const [picked, setPicked] = useState<number | null>(null)
  const max = Math.max(...weeks.map((w) => w.revenue), 1)
  const last = weeks.length - 1

  function slotClass(i: number) {
    const edge = i < 2 ? ' start' : i > last - 2 ? ' end' : ''
    return `chart-slot${edge}${i === picked ? ' is-picked' : ''}`
  }

  return (
    <figure className="chart">
      <div className="chart-plot" aria-hidden="true">
        {weeks.map((week, i) => (
          <div
            key={week.weekStart}
            className={slotClass(i)}
            data-week={week.weekStart}
            style={{ '--bar': `${(week.revenue / max) * 100}%` } as CSSProperties}
            onClick={() => setPicked(i === picked ? null : i)}
          >
            <div className="chart-tip">
              <span className="strong">Semana de {formatWeek(week.weekStart)}</span>
              <span>{formatMoney(week.revenue)}</span>
              <span className="muted">{plural(week.orders, 'OS concluída', 'OS concluídas')}</span>
            </div>
            {i === last && <span className="chart-value">{formatMoney(week.revenue)}</span>}
            <div className={`chart-bar${i === last ? ' current' : ''}`} />
          </div>
        ))}
      </div>
      <div className="chart-axis" aria-hidden="true">
        {weeks.map((week, i) => (
          <span key={week.weekStart}>{i === last ? 'Esta semana' : formatWeek(week.weekStart)}</span>
        ))}
      </div>
      <table className="visually-hidden">
        <caption>Faturamento por semana</caption>
        <thead>
          <tr>
            <th scope="col">Semana</th>
            <th scope="col">Faturamento</th>
            <th scope="col">OS concluídas</th>
          </tr>
        </thead>
        <tbody>
          {weeks.map((week) => (
            <tr key={week.weekStart}>
              <th scope="row">{formatWeek(week.weekStart)}</th>
              <td>{formatMoney(week.revenue)}</td>
              <td>{week.orders}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </figure>
  )
}
