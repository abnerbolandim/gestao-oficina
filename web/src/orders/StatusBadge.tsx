import type { ServiceOrderStatus } from '../api/types'
import { statusLabels } from './status'

export function StatusBadge({ status }: { status: ServiceOrderStatus }) {
  return <span className={`badge badge-${status}`}>{statusLabels[status]}</span>
}
