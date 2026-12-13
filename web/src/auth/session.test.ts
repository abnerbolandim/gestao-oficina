import { describe, expect, it } from 'vitest'
import { clearSession, loadSession, saveSession } from './session'

const session = {
  token: 'abc',
  expiresAt: '2026-12-13T20:00:00Z',
  name: 'Ana Atendente',
  role: 'atendente' as const,
}

describe('session', () => {
  it('comes back after a reload while it is still valid', () => {
    saveSession(session)
    expect(loadSession(Date.parse('2026-12-13T19:59:00Z'))).toEqual(session)
  })

  it('is thrown away once it expires', () => {
    saveSession(session)
    expect(loadSession(Date.parse('2026-12-13T20:00:00Z'))).toBeNull()
    expect(localStorage.getItem('oficina.session')).toBeNull()
  })

  it('ignores broken data', () => {
    localStorage.setItem('oficina.session', '{not json')
    expect(loadSession()).toBeNull()
  })

  it('is removed on logout', () => {
    saveSession(session)
    clearSession()
    expect(loadSession(Date.parse('2026-12-13T19:00:00Z'))).toBeNull()
  })
})
