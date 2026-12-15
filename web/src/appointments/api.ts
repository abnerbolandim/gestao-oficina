import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../api/client'
import type { Appointment, ServiceOrder, Slot } from '../api/types'

export const agendaDays = 7

export function useAgenda(from: string) {
  return useQuery({
    queryKey: ['appointments', from],
    queryFn: ({ signal }) => api<Appointment[]>(`/appointments?from=${from}&days=${agendaDays}`, { signal }),
  })
}

export function useSlots(date: string, enabled: boolean) {
  return useQuery({
    queryKey: ['appointments', 'slots', date],
    queryFn: ({ signal }) => api<Slot[]>(`/appointments/slots?date=${date}`, { signal }),
    enabled,
  })
}

export function useBook() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: { vehicleId: string; date: string; time: string; reason: string }) =>
      api<Appointment>('/appointments', { method: 'POST', body: input }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['appointments'] }),
  })
}

export function useCancelAppointment() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api<Appointment>(`/appointments/${id}/cancel`, { method: 'POST' }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['appointments'] }),
  })
}

export function useCarArrived() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api<ServiceOrder>(`/appointments/${id}/open-order`, { method: 'POST' }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['appointments'] })
      queryClient.invalidateQueries({ queryKey: ['orders'] })
    },
  })
}
