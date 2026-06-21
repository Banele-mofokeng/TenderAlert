import { create } from 'zustand'
import { AuthResponse, SmmeProfile, TOKEN_KEY } from '../api/client'

interface AuthUser {
  userId: string
  email: string
  role: string
}

interface AppState {
  token: string | null
  user: AuthUser | null
  profile: SmmeProfile | null
  setProfile: (profile: SmmeProfile) => void
  setAuth: (res: AuthResponse) => void
  logout: () => void
}

const USER_KEY = 'ta_user'

function loadUser(): AuthUser | null {
  const raw = localStorage.getItem(USER_KEY)
  return raw ? (JSON.parse(raw) as AuthUser) : null
}

export const useAppStore = create<AppState>(set => ({
  token: localStorage.getItem(TOKEN_KEY),
  user: loadUser(),
  profile: null,
  setProfile: profile => set({ profile }),
  setAuth: res => {
    const user = { userId: res.userId, email: res.email, role: res.role }
    localStorage.setItem(TOKEN_KEY, res.token)
    localStorage.setItem(USER_KEY, JSON.stringify(user))
    set({ token: res.token, user })
  },
  logout: () => {
    localStorage.removeItem(TOKEN_KEY)
    localStorage.removeItem(USER_KEY)
    set({ token: null, user: null, profile: null })
  },
}))
