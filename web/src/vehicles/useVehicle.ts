import { useQuery } from '@tanstack/react-query'
import { api } from '../api/client'
import type { Vehicle } from '../api/types'

export function useVehicle(id: string | undefined) {
  return useQuery({
    queryKey: ['vehicles', 'one', id],
    queryFn: ({ signal }) => api<Vehicle>(`/vehicles/${id}`, { signal }),
    enabled: Boolean(id),
  })
}
