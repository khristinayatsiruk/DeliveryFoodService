import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { configureApi } from '../api/client'
import { authApi, profileApi } from '../api/endpoints'
import type { AuthResponse, User } from '../api/types'

const STORAGE_KEY = 'food-delivery.auth'

interface StoredSession {
  token: string
  expiresAt: string
  user: User
}

interface AuthState {
  user: User | null
  token: string | null
  isCustomer: boolean
  login: (email: string, password: string) => Promise<User>
  register: (data: { email: string; password: string; fullName: string; phone: string | null }) => Promise<User>
  logout: () => void
  refreshUser: () => Promise<void>
  setUser: (user: User) => void
}

const AuthContext = createContext<AuthState | null>(null)

function loadSession(): StoredSession | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (!raw) return null
    const session = JSON.parse(raw) as StoredSession
    return new Date(session.expiresAt) > new Date() ? session : null
  } catch {
    return null
  }
}

let currentToken: string | null = loadSession()?.token ?? null

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<StoredSession | null>(loadSession)

  const save = useCallback((next: StoredSession | null) => {
    currentToken = next?.token ?? null
    if (next) localStorage.setItem(STORAGE_KEY, JSON.stringify(next))
    else localStorage.removeItem(STORAGE_KEY)
    setSession(next)
  }, [])

  const logout = useCallback(() => save(null), [save])

  useEffect(() => {
    configureApi(() => currentToken, logout)
  }, [logout])

  useEffect(() => {
    if (!session) return
    const timeout = new Date(session.expiresAt).getTime() - Date.now()
    const timer = window.setTimeout(logout, Math.max(0, Math.min(timeout, 2147483647)))
    return () => window.clearTimeout(timer)
  }, [session, logout])

  const accept = useCallback((response: AuthResponse) => {
    save({ token: response.accessToken, expiresAt: response.expiresAt, user: response.user })
    return response.user
  }, [save])

  const setUser = useCallback((user: User) => {
    setSession(prev => {
      if (!prev) return prev
      const next = { ...prev, user }
      localStorage.setItem(STORAGE_KEY, JSON.stringify(next))
      return next
    })
  }, [])

  const refreshUser = useCallback(async () => {
    if (!currentToken) return
    setUser(await profileApi.get())
  }, [setUser])

  const value = useMemo<AuthState>(() => ({
    user: session?.user ?? null,
    token: session?.token ?? null,
    isCustomer: session?.user.role === 'Customer',
    login: async (email, password) => accept(await authApi.login(email, password)),
    register: async data => accept(await authApi.register(data)),
    logout,
    refreshUser,
    setUser
  }), [session, accept, logout, refreshUser, setUser])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('AuthProvider is missing')
  return ctx
}
