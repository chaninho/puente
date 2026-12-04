export interface DemoAccount {
  label: string
  email: string
  password: string
}

export const DEMO_ACCOUNTS: DemoAccount[] = [
  { label: 'Estudiante', email: 'estudiante@udec.cl', password: 'Demo1234!' },
  { label: 'Estudiante 2', email: 'estudiante2@ubiobio.cl', password: 'Demo1234!' },
  { label: 'Empleador', email: 'empleador@cafebiobio.cl', password: 'Demo1234!' },
  { label: 'Empleador 2', email: 'rodrigo@puente.cl', password: 'Demo1234!' },
  { label: 'Admin', email: 'admin@puente.cl', password: 'Admin1234!' },
]

const STORAGE_KEY = 'puente.demo-passwords'
const DEMO_EMAILS = new Set(DEMO_ACCOUNTS.map((account) => account.email))

export const DEMO_MODE =
  import.meta.env.DEV || import.meta.env.VITE_DEMO_MODE === 'true'

function readPasswords(): Record<string, string> {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY)
    if (!raw) return {}

    const parsed: unknown = JSON.parse(raw)
    return parsed && typeof parsed === 'object' ? (parsed as Record<string, string>) : {}
  } catch {
    return {}
  }
}

export function getDemoPassword(email: string, fallback: string) {
  return readPasswords()[email.toLowerCase()] ?? fallback
}

export function isDemoAccount(email: string) {
  return DEMO_EMAILS.has(email.toLowerCase())
}

export function rememberDemoPassword(email: string, password: string) {
  if (!DEMO_MODE || !isDemoAccount(email)) return

  const passwords = readPasswords()
  passwords[email.toLowerCase()] = password
  window.localStorage.setItem(STORAGE_KEY, JSON.stringify(passwords))
}

export function forgetDemoPasswords() {
  window.localStorage.removeItem(STORAGE_KEY)
}
