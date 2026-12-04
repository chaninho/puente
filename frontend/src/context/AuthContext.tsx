import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react'
import { api } from '@/lib/api'
import { tokenStore } from '@/lib/tokens'
import {
  isEmailVerificationChallenge,
  type AuthResponse,
  type AuthResult,
  type EmailVerificationChallenge,
  type Role,
  type UserSummary,
} from '@/lib/types'

interface AuthContextValue {
  user: UserSummary | null
  loading: boolean
  login: (email: string, password: string) => Promise<UserSummary>
  registerStudent: (payload: Record<string, unknown>) => Promise<UserSummary | EmailVerificationChallenge>
  registerEmployer: (payload: Record<string, unknown>) => Promise<UserSummary | EmailVerificationChallenge>
  verifyEmail: (email: string, code: string) => Promise<UserSummary>
  logout: () => Promise<void>
  refreshUser: () => Promise<void>
  hasRole: (...roles: Role[]) => boolean
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserSummary | null>(null)
  const [loading, setLoading] = useState(true)
  const booted = useRef(false)

  const applySession = useCallback((data: AuthResponse) => {
    tokenStore.setAccess(data.accessToken)
    tokenStore.setRefresh(data.refreshToken)
    setUser(data.user)
    return data.user
  }, [])

  const refreshUser = useCallback(async () => {
    try {
      const { data } = await api.get<UserSummary>('/auth/me')
      setUser(data)
    } catch {
      tokenStore.clear()
      setUser(null)
    }
  }, [])

  useEffect(() => {
    if (booted.current) return
    booted.current = true

    async function boot() {
      const refreshToken = tokenStore.getRefresh()
      if (!refreshToken) {
        setLoading(false)
        return
      }

      try {
        const { data } = await api.post<AuthResponse>('/auth/refresh', { refreshToken })
        applySession(data)
      } catch {
        tokenStore.clear()
      } finally {
        setLoading(false)
      }
    }

    void boot()
  }, [applySession])

  useEffect(() => {
    function onExpired() {
      setUser(null)
    }
    window.addEventListener('puente:session-expired', onExpired)
    return () => window.removeEventListener('puente:session-expired', onExpired)
  }, [])

  const login = useCallback(
    async (email: string, password: string) => {
      const { data } = await api.post<AuthResponse>('/auth/login', { email, password })
      return applySession(data)
    },
    [applySession],
  )

  const registerStudent = useCallback(
    async (payload: Record<string, unknown>) => {
      const { data } = await api.post<AuthResult>('/auth/register/student', payload)
      return isEmailVerificationChallenge(data) ? data : applySession(data)
    },
    [applySession],
  )

  const registerEmployer = useCallback(
    async (payload: Record<string, unknown>) => {
      const { data } = await api.post<AuthResult>('/auth/register/employer', payload)
      return isEmailVerificationChallenge(data) ? data : applySession(data)
    },
    [applySession],
  )

  const verifyEmail = useCallback(
    async (email: string, code: string) => {
      const { data } = await api.post<AuthResponse>('/auth/verify-email', { email, code })
      return applySession(data)
    },
    [applySession],
  )

  const logout = useCallback(async () => {
    const refreshToken = tokenStore.getRefresh()
    try {
      if (refreshToken) await api.post('/auth/logout', { refreshToken })
    } catch {
      // La sesión local se cierra igual.
    } finally {
      tokenStore.clear()
      setUser(null)
    }
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      loading,
      login,
      registerStudent,
      registerEmployer,
      verifyEmail,
      logout,
      refreshUser,
      hasRole: (...roles: Role[]) => !!user && roles.includes(user.role),
    }),
    [user, loading, login, registerStudent, registerEmployer, verifyEmail, logout, refreshUser],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth debe usarse dentro de AuthProvider')
  return context
}
