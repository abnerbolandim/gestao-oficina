import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../api/client'
import type { Customer, CustomerInput, Paged } from '../api/types'

export const pageSize = 20

export function useCustomers(search: string, page: number) {
  return useQuery({
    queryKey: ['customers', { search, page }],
    queryFn: ({ signal }) => {
      const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
      if (search) params.set('search', search)
      return api<Paged<Customer>>(`/customers?${params}`, { signal })
    },
    placeholderData: keepPreviousData,
  })
}

export function useSaveCustomer() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id?: string; input: CustomerInput }) =>
      id
        ? api<Customer>(`/customers/${id}`, {
            method: 'PUT',
            body: { name: input.name, phone: input.phone, email: input.email },
          })
        : api<Customer>('/customers', { method: 'POST', body: input }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['customers'] }),
  })
}

export function useDeleteCustomer() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (id: string) => api<void>(`/customers/${id}`, { method: 'DELETE' }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['customers'] }),
  })
}
