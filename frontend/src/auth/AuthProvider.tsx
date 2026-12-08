import { useState, type ReactNode } from 'react'
import { api } from '../api/client'
import { AuthContext, type User } from './context'

const STORAGE_KEY = 'genomix.user'

function loadUser(): User | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    return raw ? (JSON.parse(raw) as User) : null
  } catch {
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(loadUser)

  async function login(name: string) {
    const found = await api<User>('/auth/login', {
      method: 'POST',
      body: JSON.stringify({ name }),
    })
    localStorage.setItem(STORAGE_KEY, JSON.stringify(found))
    setUser(found)
  }

  function logout() {
    localStorage.removeItem(STORAGE_KEY)
    setUser(null)
  }

  return <AuthContext.Provider value={{ user, login, logout }}>{children}</AuthContext.Provider>
}
