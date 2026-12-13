import type { Role } from '../api/types'

export type Session = {
  token: string
  expiresAt: string
  name: string
  role: Role
}

const key = 'oficina.session'

export function loadSession(now = Date.now()): Session | null {
  try {
    const raw = localStorage.getItem(key)
    if (!raw) return null
    const session = JSON.parse(raw) as Session
    if (!session.token || new Date(session.expiresAt).getTime() <= now) {
      localStorage.removeItem(key)
      return null
    }
    return session
  } catch {
    localStorage.removeItem(key)
    return null
  }
}

export function saveSession(session: Session) {
  localStorage.setItem(key, JSON.stringify(session))
}

export function clearSession() {
  localStorage.removeItem(key)
}

export const roleLabels: Record<Role, string> = {
  atendente: 'Atendente',
  mecanico: 'Mecânico',
}
