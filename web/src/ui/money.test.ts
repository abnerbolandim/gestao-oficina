import { describe, expect, it } from 'vitest'
import { formatMoney } from './money'

describe('money', () => {
  it('writes reais the Brazilian way', () => {
    expect(formatMoney(1251.6)).toBe('R$ 1.251,60')
    expect(formatMoney(0)).toBe('R$ 0,00')
  })
})
