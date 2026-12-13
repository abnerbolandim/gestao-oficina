import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { api } from '../api/client'
import type { Paged, Part } from '../api/types'

export const pageSize = 20

export function useParts(search: string, page: number) {
  return useQuery({
    queryKey: ['parts', { search, page }],
    queryFn: ({ signal }) => {
      const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
      if (search) params.set('search', search)
      return api<Paged<Part>>(`/parts?${params}`, { signal })
    },
    placeholderData: keepPreviousData,
  })
}
