import { Routes, Route, NavLink, Navigate, useLocation } from 'react-router-dom'
import Landing from './pages/Landing'
import TenderFeed from './pages/TenderFeed'
import ProfileSetup from './pages/ProfileSetup'
import Matches from './pages/Matches'
import Login from './pages/Login'
import Billing from './pages/Billing'
import BillingCallback from './pages/BillingCallback'
import { useAppStore } from './store/useAppStore'

const navClass = ({ isActive }: { isActive: boolean }) =>
  `font-mono text-[11px] uppercase tracking-[0.16em] px-3 py-2 rounded transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink ${
    isActive ? 'text-ink bg-ink/5' : 'text-muted hover:text-ink'
  }`

function Shell({ children }: { children: React.ReactNode }) {
  const user = useAppStore(s => s.user)
  const logout = useAppStore(s => s.logout)

  return (
    <div className="min-h-screen bg-paper text-ink antialiased">
      <header className="bg-paper/85 backdrop-blur border-b border-ink/10 sticky top-0 z-20">
        <div className="max-w-5xl mx-auto px-5 py-3 flex items-center justify-between gap-4">
          <NavLink to="/app" className="flex items-center gap-2 shrink-0">
            <span className="grid h-7 w-7 place-items-center rounded-sm bg-signal text-white text-sm font-bold">T</span>
            <span className="font-display text-lg font-extrabold tracking-tight text-ink hidden sm:inline">TenderAlert</span>
          </NavLink>
          <nav className="flex gap-0.5 items-center">
            <NavLink to="/app" end className={navClass}>Tenders</NavLink>
            <NavLink to="/matches" className={navClass}>Matches</NavLink>
            <NavLink to="/profile" className={navClass}>Profile</NavLink>
            <NavLink to="/billing" className={navClass}>Billing</NavLink>
            <span className="ml-3 font-mono text-[11px] text-muted hidden md:inline">{user?.email}</span>
            <button
              onClick={logout}
              className="ml-1 font-mono text-[11px] uppercase tracking-[0.16em] px-3 py-2 rounded text-muted hover:text-stamp transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink"
            >
              Sign out
            </button>
          </nav>
        </div>
      </header>

      <main className="max-w-5xl mx-auto px-5 py-8">{children}</main>
    </div>
  )
}

function RequireAuth({ children }: { children: React.ReactNode }) {
  const token = useAppStore(s => s.token)
  const location = useLocation()
  if (!token) return <Navigate to="/login" state={{ from: location }} replace />
  return <Shell>{children}</Shell>
}

export default function App() {
  const token = useAppStore(s => s.token)

  return (
    <Routes>
      {/* Public marketing landing. Authed users skip straight to the app. */}
      <Route path="/" element={token ? <Navigate to="/app" replace /> : <Landing />} />
      <Route path="/login" element={token ? <Navigate to="/app" replace /> : <Login />} />
      <Route path="/app" element={<RequireAuth><TenderFeed /></RequireAuth>} />
      <Route path="/matches" element={<RequireAuth><Matches /></RequireAuth>} />
      <Route path="/profile" element={<RequireAuth><ProfileSetup /></RequireAuth>} />
      <Route path="/billing" element={<RequireAuth><Billing /></RequireAuth>} />
      <Route path="/billing/callback" element={<RequireAuth><BillingCallback /></RequireAuth>} />
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
