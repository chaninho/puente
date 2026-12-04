import axios, { AxiosError, type AxiosRequestConfig } from 'axios'
import { tokenStore } from './tokens'
import type { AuthResponse } from './types'

export const API_URL =
  (import.meta.env.VITE_API_URL as string | undefined) || 'http://localhost:5080/api/v1'

export const api = axios.create({
  baseURL: API_URL,
  headers: { 'Content-Type': 'application/json' },
})

const refreshClient = axios.create({ baseURL: API_URL })

api.interceptors.request.use((config) => {
  const token = tokenStore.getAccess()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

let refreshing: Promise<string> | null = null

async function refreshAccessToken(): Promise<string> {
  const refreshToken = tokenStore.getRefresh()
  if (!refreshToken) throw new Error('Sin sesión')

  const { data } = await refreshClient.post<AuthResponse>('/auth/refresh', { refreshToken })
  tokenStore.setAccess(data.accessToken)
  tokenStore.setRefresh(data.refreshToken)
  return data.accessToken
}

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const original = error.config as (AxiosRequestConfig & { _retry?: boolean }) | undefined
    const isAuthCall = original?.url?.includes('/auth/login') || original?.url?.includes('/auth/refresh')

    if (error.response?.status === 401 && original && !original._retry && !isAuthCall) {
      original._retry = true
      try {
        refreshing ??= refreshAccessToken().finally(() => {
          refreshing = null
        })
        const token = await refreshing
        original.headers = { ...(original.headers ?? {}), Authorization: `Bearer ${token}` }
        return api(original)
      } catch {
        tokenStore.clear()
        window.dispatchEvent(new Event('puente:session-expired'))
      }
    }

    return Promise.reject(error)
  },
)

export interface ApiError {
  message: string
  status?: number
  code?: string
  errors?: Record<string, string[]>
}

export function getApiError(error: unknown): ApiError {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as
      | { title?: string; detail?: string; code?: string; errors?: Record<string, string[]> }
      | undefined

    return {
      message:
        data?.errors
          ? Object.values(data.errors).flat()[0] ??
            data?.title ??
            'Revisa los datos ingresados.'
          : data?.detail ?? data?.title ?? 'No pudimos completar la operación.',
      status: error.response?.status,
      code: data?.code,
      errors: data?.errors,
    }
  }

  if (error instanceof Error) return { message: error.message }
  return { message: 'Ocurrió un error inesperado.' }
}

export async function downloadFile(id: string): Promise<Blob> {
  const { data } = await api.get(`/files/${id}`, { responseType: 'blob' })
  return data as Blob
}

export function openAuthenticatedFile(id: string, fileName = 'archivo') {
  void downloadFile(id).then((blob) => {
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = fileName
    link.rel = 'noopener'
    link.click()
    setTimeout(() => URL.revokeObjectURL(url), 30_000)
  })
}
