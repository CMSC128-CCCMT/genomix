import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/useAuth'

export default function LoginPage() {
  const { user, login } = useAuth()
  const navigate = useNavigate()
  const [name, setName] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  if (user) return <Navigate to="/" replace />

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (!name.trim()) {
      setError('Enter your name')
      return
    }
    setBusy(true)
    try {
      await login(name.trim())
      navigate('/', { replace: true })
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Something went wrong')
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="login">
      <form className="login-card" onSubmit={onSubmit} noValidate>
        <h1>Genomix</h1>
        <p className="login-sub">Log in with your name</p>
        <label htmlFor="name">Name</label>
        <input
          id="name"
          value={name}
          autoFocus
          autoComplete="username"
          onChange={(e) => {
            setName(e.target.value)
            setError('') // error clears when the input is edited
          }}
        />
        <p className="field-error" role="alert">{error}</p>
        <button type="submit" disabled={busy}>{busy ? 'Logging in…' : 'Log in'}</button>
      </form>
    </main>
  )
}
