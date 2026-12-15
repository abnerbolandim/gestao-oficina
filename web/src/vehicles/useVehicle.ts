import { useQuery } from '@tanstack/react-query'
import { api } from '../api/client'
import type { Vehicle, VehicleHistory } from '../api/types'

export function useVehicle(id: string | undefined) {
  return useQuery({
    queryKey: ['vehicles', 'one', id],
    queryFn: ({ signal }) => api<Vehicle>(`/vehicles/${id}`, { signal }),
    enabled: Boolean(id),
  })
}

export function useVehicleHistory(id: string) {
  return useQuery({
    queryKey: ['vehicles', 'history', id],
    queryFn: ({ signal }) => api<VehicleHistory>(`/vehicles/${id}/history`, { signal }),
  })
}
