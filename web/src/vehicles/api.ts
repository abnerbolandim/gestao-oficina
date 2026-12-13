import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../api/client'
import type { Paged, Vehicle, VehicleInput } from '../api/types'

export const pageSize = 20

export function useVehicles(search: string, page: number) {
  return useQuery({
    queryKey: ['vehicles', { search, page }],
    queryFn: ({ signal }) => {
      const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
      if (search) params.set('search', search)
      return api<Paged<Vehicle>>(`/vehicles?${params}`, { signal })
    },
    placeholderData: keepPreviousData,
  })
}

export function useSaveVehicle() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id?: string; input: VehicleInput }) =>
      id
        ? api<Vehicle>(`/vehicles/${id}`, {
            method: 'PUT',
            body: { brand: input.brand, model: input.model, year: input.year },
          })
        : api<Vehicle>('/vehicles', { method: 'POST', body: input }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['vehicles'] }),
  })
}

export function useDeleteVehicle() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api<void>(`/vehicles/${id}`, { method: 'DELETE' }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['vehicles'] }),
  })
}
