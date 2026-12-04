import { afterEach, describe, expect, it } from 'vitest'
import {
  dateLong,
  dateShort,
  initials,
  money,
  pluralize,
  timeRange,
} from './format'
import { tokenStore } from './tokens'

describe('money', () => {
  it('formats CLP without decimals', () => {
    expect(money(150000)).toBe('$150.000')
  })

  it('appends the payment unit label', () => {
    expect(money(20000, 'Hora')).toBe('$20.000 por hora')
  })

  it('falls back to "A convenir" when value is missing', () => {
    expect(money(null)).toBe('A convenir')
    expect(money(undefined)).toBe('A convenir')
  })
})

describe('dates', () => {
  it('formats long and short dates in Spanish', () => {
    expect(dateLong('2026-03-09T12:00:00Z')).toContain('2026')
    expect(dateShort('2026-03-09T12:00:00Z')).toContain('2026')
  })

  it('returns an em dash for missing values', () => {
    expect(dateLong(null)).toBe('—')
    expect(dateShort(undefined)).toBe('—')
  })
})

describe('initials', () => {
  it('uses the first letter of the first two words', () => {
    expect(initials('María José Rojas')).toBe('MJ')
  })

  it('handles a single word and extra spaces', () => {
    expect(initials('  Camila  ')).toBe('C')
  })
})

describe('timeRange', () => {
  it('trims seconds from both ends', () => {
    expect(timeRange('09:00:00', '13:30:00')).toBe('09:00 – 13:30')
  })
})

describe('pluralize', () => {
  it('picks the singular for one and plural otherwise', () => {
    expect(pluralize(1, 'oferta', 'ofertas')).toBe('oferta')
    expect(pluralize(0, 'oferta', 'ofertas')).toBe('ofertas')
    expect(pluralize(3, 'oferta', 'ofertas')).toBe('ofertas')
  })
})

describe('tokenStore', () => {
  afterEach(() => tokenStore.clear())

  it('keeps the access token in memory and refresh token in session storage', () => {
    tokenStore.setAccess('access-123')
    tokenStore.setRefresh('refresh-456')

    expect(tokenStore.getAccess()).toBe('access-123')
    expect(sessionStorage.getItem('puente.refresh')).toBe('refresh-456')
  })

  it('clears both tokens', () => {
    tokenStore.setAccess('access-123')
    tokenStore.setRefresh('refresh-456')
    tokenStore.clear()

    expect(tokenStore.getAccess()).toBeNull()
    expect(tokenStore.getRefresh()).toBeNull()
  })
})
