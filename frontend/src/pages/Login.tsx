import { useState } from 'react'
import { useNavigate, useSearchParams, Link } from 'react-router-dom'
import { login, register } from '../api/client'
import { useAppStore } from '../store/useAppStore'

export default function Login() {
  const navigate = useNavigate()
  const setAuth = useAppStore(s => s.setAuth)
  const [params] = useSearchParams()

  const [mode, setMode] = useState<'login' | 'register'>(
    params.get('mode') === 'register' ? 'register' : 'login',
  )
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const isRegister = mode === 'register'

  async function submit(e: React.FormEvent) {
    e.preventDefault()
    setError(null)
    setBusy(true)
    try {
      const res = isRegister ? await register(email, password) : await login(email, password)
      setAuth(res)
      navigate('/app')
    } catch (err: any) {
      setError(err.response?.data ?? 'Something went wrong. Try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="min-h-screen flex items-center justify-center bg-paper text-ink px-4">
      <div className="w-full max-w-sm bg-white border border-ink/15 rounded-2xl shadow-[0_24px_60px_-30px_rgba(15,42,67,0.45)] p-8">
        <Link to="/" className="flex items-center gap-2 mb-6 w-fit">
          <span className="grid h-7 w-7 place-items-center rounded-sm bg-signal text-white text-sm font-bold">T</span>
          <h1 className="font-display text-xl font-extrabold tracking-tight text-ink">TenderAlert</h1>
        </Link>

        <h2 className="font-display text-xl font-bold text-ink mb-1">
          {isRegister ? 'Create your account' : 'Welcome back'}
        </h2>
        <p className="text-sm text-ink/60 mb-6">
          {isRegister ? 'Start matching tenders in minutes.' : 'Sign in to see your matches.'}
        </p>

        <form onSubmit={submit} className="space-y-4">
          <div>
            <label className="block font-mono text-[11px] uppercase tracking-[0.12em] text-muted mb-1">Email</label>
            <input
              type="email"
              required
              value={email}
              onChange={e => setEmail(e.target.value)}
              className="w-full rounded-lg border border-ink/20 px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink"
              placeholder="you@company.co.za"
            />
          </div>
          <div>
            <label className="block font-mono text-[11px] uppercase tracking-[0.12em] text-muted mb-1">Password</label>
            <input
              type="password"
              required
              minLength={8}
              value={password}
              onChange={e => setPassword(e.target.value)}
              className="w-full rounded-lg border border-ink/20 px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink"
              placeholder={isRegister ? 'At least 8 characters' : '••••••••'}
            />
          </div>

          {error && <p className="text-sm text-stamp">{error}</p>}

          <button
            type="submit"
            disabled={busy}
            className="w-full bg-signal text-white rounded-lg py-2.5 text-sm font-semibold hover:brightness-95 disabled:opacity-50 transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-offset-2 focus-visible:ring-ink"
          >
            {busy ? 'Please wait…' : isRegister ? 'Create account' : 'Sign in'}
          </button>
        </form>

        <p className="text-sm text-ink/60 mt-6 text-center">
          {isRegister ? 'Already have an account?' : "Don't have an account?"}{' '}
          <button
            type="button"
            onClick={() => {
              setMode(isRegister ? 'login' : 'register')
              setError(null)
            }}
            className="text-signal font-semibold hover:underline"
          >
            {isRegister ? 'Sign in' : 'Register'}
          </button>
        </p>
      </div>
    </div>
  )
}
