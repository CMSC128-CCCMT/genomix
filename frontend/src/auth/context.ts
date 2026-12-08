import { createContext } from 'react'

export interface User {
  userID: string
  username: string
}

export interface AuthContextValue {
  user: User | null
  login: (name: string) => Promise<void>
  logout: () => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)
