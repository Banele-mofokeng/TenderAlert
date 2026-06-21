import { Routes, Route, NavLink, Navigate, useLocation } from 'react-router-dom'
import TenderFeed from './pages/TenderFeed'
import ProfileSetup from './pages/ProfileSetup'
import Matches from './pages/Matches'
import Login from './pages/Login'
import Billing from './pages/Billing'
import BillingCallback from './pages/BillingCallback'
import { useAppStore } from './store/useAppStore'

const navClass = ({ isActive }: { isActive: boolean }) =>
  `px-4 py-2 rounded-lg text-sm font-medium transition ${
    isActive ? 'bg-brand-700 text-white' : 'text-gray-600 hover:bg-gray-100'
  }`

function Shell({ children }: { children: React.ReactNode }) {
  const user = useAppStore(s => s.user)
  const logout = useAppStore(s => s.logout)

  return (
    <div className="min-h-screen">
      <header className="bg-white border-b sticky top-0 z-10">
        <div className="max-w-5xl mx-auto px-4 py-3 flex items-center justify-between">
          <div className="flex items-center gap-2">
            <span className="text-xl">🔔</span>
            <h1 className="text-lg font-bold text-brand-700">TenderAlert</h1>
          </div>
          <nav className="flex gap-1 items-center">
            <NavLink to="/" end className={navClass}>Tenders</NavLink>
            <NavLink to="/matches" className={navClass}>My Matches</NavLink>
            <NavLink to="/profile" className={navClass}>Profile</NavLink>
            <NavLink to="/billing" className={navClass}>Billing</NavLink>
            <span className="ml-3 text-sm text-gray-400 hidden sm:inline">{user?.email}</span>
            <button
              onClick={logout}
              className="ml-1 px-3 py-2 rounded-lg text-sm font-medium text-gray-600 hover:bg-gray-100 transition"
            >
              Sign out
            </button>
          </nav>
        </div>
      </header>

      <main className="max-w-5xl mx-auto px-4 py-6">{children}</main>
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
      <Route path="/login" element={token ? <Navigate to="/" replace /> : <Login />} />
      <Route path="/" element={<RequireAuth><TenderFeed /></RequireAuth>} />
      <Route path="/matches" element={<RequireAuth><Matches /></RequireAuth>} />
      <Route path="/profile" element={<RequireAuth><ProfileSetup /></RequireAuth>} />
      <Route path="/billing" element={<RequireAuth><Billing /></RequireAuth>} />
      <Route path="/billing/callback" element={<RequireAuth><BillingCallback /></RequireAuth>} />
    </Routes>
  )
}
