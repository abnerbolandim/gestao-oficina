import { describe, expect, it } from 'vitest'
import { addDays, formatDay, isSunday, shopDay, shopTime, slotLabel } from './dates'

describe('agenda dates', () => {
  it('uses the shop clock in Brasília, not the computer clock', () => {
    expect(shopDay('2026-12-16T02:30:00Z')).toBe('2026-12-15')
    expect(shopTime('2026-12-15T13:00:00Z')).toBe('10:00')
  })

  it('walks across months and finds sundays', () => {
    expect(addDays('2026-12-30', 3)).toBe('2027-01-02')
    expect(isSunday('2026-12-20')).toBe(true)
    expect(isSunday('2026-12-21')).toBe(false)
  })

  it('writes the day the way people say it', () => {
    expect(formatDay('2026-12-15')).toBe('Terça-feira, 15/12')
    expect(slotLabel('08:30:00')).toBe('08:30')
  })
})
