import { describe, expect, it } from 'vitest'
import { formatCpf, formatPhone, formatPlate, onlyDigits } from './format'

describe('format', () => {
  it('keeps only digits', () => {
    expect(onlyDigits('529.982.247-25')).toBe('52998224725')
  })

  it('masks a CPF while it is typed', () => {
    expect(formatCpf('529')).toBe('529')
    expect(formatCpf('5299822')).toBe('529.982.2')
    expect(formatCpf('52998224725')).toBe('529.982.247-25')
    expect(formatCpf('5299822472599')).toBe('529.982.247-25')
  })

  it('cleans a plate to seven uppercase letters and digits', () => {
    expect(formatPlate('abc-1d23')).toBe('ABC1D23')
    expect(formatPlate('ABC 1234 9')).toBe('ABC1234')
  })

  it('masks landline and mobile phones', () => {
    expect(formatPhone('')).toBe('')
    expect(formatPhone('1933445566')).toBe('(19) 3344-5566')
    expect(formatPhone('19987654321')).toBe('(19) 98765-4321')
  })
})
