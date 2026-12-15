import { useIsFetching, useIsMutating } from '@tanstack/react-query'
import { useEffect, useState } from 'react'

const slowAfterMs = 3_000

export function ServerWakeNotice() {
  const busy = useIsFetching() + useIsMutating() > 0
  const [slow, setSlow] = useState(false)

  useEffect(() => {
    if (!busy) return
    const timer = setTimeout(() => setSlow(true), slowAfterMs)
    return () => {
      clearTimeout(timer)
      setSlow(false)
    }
  }, [busy])

  if (!busy || !slow) return null

  return (
    <p role="status" className="wake-notice">
      Acordando o servidor… No plano gratuito isso pode levar até 1 minuto.
    </p>
  )
}
