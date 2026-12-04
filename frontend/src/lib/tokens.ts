const REFRESH_KEY = 'puente.refresh'

let accessToken: string | null = null

export const tokenStore = {
  getAccess: () => accessToken,
  setAccess: (token: string | null) => {
    accessToken = token
  },
  getRefresh: () => sessionStorage.getItem(REFRESH_KEY),
  setRefresh: (token: string | null) => {
    if (token) sessionStorage.setItem(REFRESH_KEY, token)
    else sessionStorage.removeItem(REFRESH_KEY)
  },
  clear: () => {
    accessToken = null
    sessionStorage.removeItem(REFRESH_KEY)
  },
}
