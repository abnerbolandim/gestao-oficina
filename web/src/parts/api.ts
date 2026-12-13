import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../api/client'
import type { Paged, Part, PartInput } from '../api/types'

export const pageSize = 20
export const lowStockLimit = 3

export function useParts(search: string, page: number, lowStock = false) {
  return useQuery({
    queryKey: ['parts', { search, page, lowStock }],
    queryFn: ({ signal }) => {
      const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
      if (search) params.set('search', search)
      if (lowStock) params.set('lowStock', 'true')
      return api<Paged<Part>>(`/parts?${params}`, { signal })
    },
    placeholderData: keepPreviousData,
  })
}

export function useSavePart() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id?: string; input: PartInput }) =>
      id
        ? api<Part>(`/parts/${id}`, { method: 'PUT', body: { name: input.name, price: input.price } })
        : api<Part>('/parts', { method: 'POST', body: input }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['parts'] }),
  })
}

export function useRestockPart() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, quantity }: { id: string; quantity: number }) =>
      api<Part>(`/parts/${id}/restock`, { method: 'POST', body: { quantity } }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['parts'] }),
  })
}

export function useDeletePart() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api<void>(`/parts/${id}`, { method: 'DELETE' }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['parts'] }),
  })
}
