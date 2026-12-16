import type { LiveConnection } from '../live/connection'

type Handlers = {
  changed: ((areas: string[]) => void)[]
  reconnecting: (() => void)[]
  reconnected: (() => void)[]
  close: (() => void)[]
}

export type FakeLive = LiveConnection & {
  token: () => string
  stopped: boolean
  failNextStart: boolean
  emit: (areas: string[]) => void
  drop: () => void
  restore: () => void
}

export const opened: FakeLive[] = []

export function openFakeLive(token: () => string): FakeLive {
  const handlers: Handlers = { changed: [], reconnecting: [], reconnected: [], close: [] }
  const live: FakeLive = {
    token,
    stopped: false,
    failNextStart: false,
    on: (_event, handler) => handlers.changed.push(handler),
    onreconnecting: (handler) => handlers.reconnecting.push(handler),
    onreconnected: (handler) => handlers.reconnected.push(handler),
    onclose: (handler) => handlers.close.push(handler),
    start: async () => {
      if (live.failNextStart) {
        live.failNextStart = false
        throw new Error('offline')
      }
    },
    stop: async () => {
      live.stopped = true
    },
    emit: (areas) => handlers.changed.forEach((handler) => handler(areas)),
    drop: () => handlers.reconnecting.forEach((handler) => handler()),
    restore: () => handlers.reconnected.forEach((handler) => handler()),
  }
  opened.push(live)
  return live
}

export function currentLive(): FakeLive {
  const live = opened.findLast((connection) => !connection.stopped)
  if (!live) throw new Error('Nenhuma conexão ao vivo aberta.')
  return live
}
