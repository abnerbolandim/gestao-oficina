import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { openLive } from './connection'

export type LiveState = 'connecting' | 'live'

const related: Record<string, string[]> = {
  customers: ['customers', 'vehicles', 'orders', 'appointments'],
  vehicles: ['vehicles', 'customers', 'orders', 'appointments'],
  orders: ['orders', 'vehicles', 'appointments', 'dashboard'],
  parts: ['parts', 'orders', 'dashboard'],
  appointments: ['appointments', 'orders', 'dashboard'],
}

const retryDelay = 5_000

export function useLiveUpdates(token: string | undefined): LiveState {
  const queryClient = useQueryClient()
  const [state, setState] = useState<LiveState>('connecting')

  useEffect(() => {
    if (!token) return
    const connection = openLive(() => token)
    let stopped = false
    let timer: number | undefined

    function start() {
      connection.start().then(
        () => {
          if (!stopped) setState('live')
        },
        () => {
          if (!stopped) timer = window.setTimeout(start, retryDelay)
        },
      )
    }

    connection.on('changed', (areas) => {
      const keys = new Set(areas.flatMap((area) => related[area] ?? []))
      keys.forEach((key) => queryClient.invalidateQueries({ queryKey: [key] }))
    })
    connection.onreconnecting(() => setState('connecting'))
    connection.onreconnected(() => {
      setState('live')
      queryClient.invalidateQueries()
    })
    connection.onclose(() => {
      if (stopped) return
      setState('connecting')
      timer = window.setTimeout(start, retryDelay)
    })

    start()
    return () => {
      stopped = true
      window.clearTimeout(timer)
      void connection.stop()
    }
  }, [token, queryClient])

  return state
}
