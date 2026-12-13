import type { ServiceOrderStatus } from '../api/types'

export const statusLabels: Record<ServiceOrderStatus, string> = {
  Open: 'Aberta',
  InProgress: 'Em andamento',
  Done: 'Concluída',
  Cancelled: 'Cancelada',
}
