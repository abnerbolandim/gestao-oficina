import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, setToken, setUnauthorizedHandler } from '../api/client'
import type { LoginResponse } from '../api/types'
import { AuthContext, type AuthValue } from './context'
import { clearSession, loadSession, saveSession, type Session } from './session'

function startSession(): Session | null {
  const session = loadSession()
  setToken(session?.token ?? null)
  return session
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [session, setSession] = useState<Session | null>(startSession)

  const logout = useCallback(() => {
    clearSession()
    setToken(null)
    setSession(null)
    queryClient.clear()
  }, [queryClient])

  const login = useCallback(async (email: string, password: string) => {
    const response = await api<LoginResponse>('/auth/login', {
      method: 'POST',
      body: { email, password },
    })
    const next: Session = {
      token: response.token,
      expiresAt: response.expiresAt,
      name: response.name,
      role: response.role,
    }
    saveSession(next)
    setToken(next.token)
    setSession(next)
  }, [])

  useEffect(() => {
    setUnauthorizedHandler(logout)
  }, [logout])

  useEffect(() => {
    if (!session) return
    const remaining = new Date(session.expiresAt).getTime() - Date.now()
    const timer = window.setTimeout(logout, Math.max(remaining, 0))
    return () => window.clearTimeout(timer)
  }, [session, logout])

  const value = useMemo<AuthValue>(() => ({ session, login, logout }), [session, login, logout])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
