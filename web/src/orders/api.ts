import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../api/client'
import type { AuditEntry, Paged, ServiceOrder, ServiceOrderStatus, ServiceOrderSummary } from '../api/types'

export const pageSize = 20

export function useOrders(search: string, status: ServiceOrderStatus | null, page: number) {
  return useQuery({
    queryKey: ['orders', { search, status, page }],
    queryFn: ({ signal }) => {
      const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
      if (search) params.set('search', search)
      if (status) params.set('status', status)
      return api<Paged<ServiceOrderSummary>>(`/service-orders?${params}`, { signal })
    },
    placeholderData: keepPreviousData,
  })
}

export function useOrder(id: string) {
  return useQuery({
    queryKey: ['orders', 'one', id],
    queryFn: ({ signal }) => api<ServiceOrder>(`/service-orders/${id}`, { signal }),
  })
}

export function useOrderActivity(id: string) {
  return useQuery({
    queryKey: ['orders', 'activity', id],
    queryFn: ({ signal }) => api<AuditEntry[]>(`/service-orders/${id}/activity`, { signal }),
  })
}

export function useOpenOrder() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: { vehicleId: string; complaint: string }) =>
      api<ServiceOrder>('/service-orders', { method: 'POST', body: input }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['orders'] }),
  })
}

export type OrderChange =
  | { kind: 'addService'; description: string; price: number }
  | { kind: 'removeService'; itemId: string }
  | { kind: 'addPart'; partId: string; quantity: number }
  | { kind: 'removePart'; itemId: string }
  | { kind: 'start' | 'complete' | 'cancel' }

function send(id: string, change: OrderChange) {
  const base = `/service-orders/${id}`
  switch (change.kind) {
    case 'addService':
      return api<ServiceOrder>(`${base}/services`, {
        method: 'POST',
        body: { description: change.description, price: change.price },
      })
    case 'removeService':
      return api<ServiceOrder>(`${base}/services/${change.itemId}`, { method: 'DELETE' })
    case 'addPart':
      return api<ServiceOrder>(`${base}/parts`, {
        method: 'POST',
        body: { partId: change.partId, quantity: change.quantity },
      })
    case 'removePart':
      return api<ServiceOrder>(`${base}/parts/${change.itemId}`, { method: 'DELETE' })
    default:
      return api<ServiceOrder>(`${base}/${change.kind}`, { method: 'POST' })
  }
}

export function useChangeOrder(id: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (change: OrderChange) => send(id, change),
    onSuccess: (order, change) => {
      queryClient.setQueryData(['orders', 'one', id], order)
      queryClient.invalidateQueries({ queryKey: ['orders'], refetchType: 'none' })
      queryClient.invalidateQueries({ queryKey: ['orders', 'activity', id] })
      if (change.kind === 'addPart' || change.kind === 'removePart' || change.kind === 'cancel')
        queryClient.invalidateQueries({ queryKey: ['parts'] })
    },
    onError: () => queryClient.invalidateQueries({ queryKey: ['orders', 'one', id] }),
  })
}
