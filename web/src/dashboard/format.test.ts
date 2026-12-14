import { describe, expect, it } from 'vitest'
import { formatWeek, plural } from './format'

describe('dashboard format', () => {
  it('shows the week as day and month', () => {
    expect(formatWeek('2026-12-07')).toBe('07/12')
  })

  it('picks singular or plural', () => {
    expect(plural(1, 'aberta', 'abertas')).toBe('1 aberta')
    expect(plural(3, 'aberta', 'abertas')).toBe('3 abertas')
  })
})
