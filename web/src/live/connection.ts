import { HttpTransportType, HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

export type LiveConnection = {
  on: (event: 'changed', handler: (areas: string[]) => void) => void
  onreconnecting: (handler: () => void) => void
  onreconnected: (handler: () => void) => void
  onclose: (handler: () => void) => void
  start: () => Promise<void>
  stop: () => Promise<void>
}

const url = import.meta.env.VITE_LIVE_URL || '/api/live'

export function openLive(token: () => string): LiveConnection {
  return new HubConnectionBuilder()
    .withUrl(url, {
      accessTokenFactory: token,
      skipNegotiation: true,
      transport: HttpTransportType.WebSockets,
    })
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: ({ previousRetryCount }) => Math.min(2_000 * (previousRetryCount + 1), 30_000),
    })
    .configureLogging(LogLevel.None)
    .build()
}
