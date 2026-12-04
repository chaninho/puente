import { describe, expect, it } from 'vitest'
import { formatRut, isValidPhone, isValidRut, normalizeRut } from './validation'

describe('normalizeRut', () => {
  it('removes dots and spaces but keeps the dash', () => {
    expect(normalizeRut('12.345.678-5')).toBe('12345678-5')
    expect(normalizeRut(' 12 345 678-k ')).toBe('12345678-K')
  })
})

describe('isValidRut', () => {
  it.each(['12.345.678-5', '12345678-5', '11.111.111-1', '10000500-k'])(
    'accepts valid RUT %s',
    (rut) => {
      expect(isValidRut(rut)).toBe(true)
    },
  )

  it.each(['12.345.678-4', '1234567', 'abcdefgh-1', '', '12345678'])(
    'rejects invalid RUT %s',
    (rut) => {
      expect(isValidRut(rut)).toBe(false)
    },
  )
})

describe('formatRut', () => {
  it('adds thousands separators and check digit', () => {
    expect(formatRut('123456785')).toBe('12.345.678-5')
  })

  it('uppercases the check digit K', () => {
    expect(formatRut('10000500k')).toBe('10.000.500-K')
  })

  it('handles short input', () => {
    expect(formatRut('1')).toBe('1')
  })
})

describe('isValidPhone', () => {
  it.each(['+56912345678', '+56 9 1234 5678', '912345678'])('accepts %s', (phone) => {
    expect(isValidPhone(phone)).toBe(true)
  })

  it.each(['+56221234567', '+5691234567', '12345678', 'abc'])('rejects %s', (phone) => {
    expect(isValidPhone(phone)).toBe(false)
  })
})
