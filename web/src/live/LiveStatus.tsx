import { useAuth } from '../auth/context'
import { useLiveUpdates } from './useLiveUpdates'

export function LiveStatus() {
  const { session } = useAuth()
  const state = useLiveUpdates(session?.token)

  return (
    <p
      className={`live-status ${state}`}
      title={state === 'live' ? 'A tela se atualiza sozinha quando alguém muda algo.' : undefined}
    >
      <span className="live-dot" aria-hidden="true" />
      {state === 'live' ? 'Ao vivo' : 'Conectando…'}
    </p>
  )
}
