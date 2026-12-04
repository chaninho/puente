export function normalizeRut(value: string) {
  return value.replace(/[.\s]/g, '').toUpperCase()
}

export function isValidRut(value: string) {
  const rut = normalizeRut(value)
  if (!/^\d{7,8}-[\dK]$/.test(rut)) return false
  const [body, dv] = rut.split('-')
  let sum = 0
  let multiplier = 2
  for (let i = body.length - 1; i >= 0; i -= 1) {
    sum += Number(body[i]) * multiplier
    multiplier = multiplier === 7 ? 2 : multiplier + 1
  }
  const remainder = 11 - (sum % 11)
  const expected = remainder === 11 ? '0' : remainder === 10 ? 'K' : String(remainder)
  return expected === dv
}

export function formatRut(value: string) {
  const clean = value.replace(/[^0-9kK]/g, '').toUpperCase()
  if (clean.length <= 1) return clean
  const body = clean.slice(0, -1)
  const dv = clean.slice(-1)
  const withDots = body.replace(/\B(?=(\d{3})+(?!\d))/g, '.')
  return `${withDots}-${dv}`
}

export function isValidPhone(value: string) {
  const clean = value.replace(/[\s()+-]/g, '')
  return /^569\d{8}$/.test(clean) || /^9\d{8}$/.test(clean)
}
