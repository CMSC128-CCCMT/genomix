import { NavLink } from 'react-router-dom'
import { useAuth } from '../../auth/useAuth'

const icon = (d: string) => (
  <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor"
       strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d={d} />
  </svg>
)

interface Props {
  compact?: boolean
  onLogout: () => void
}

export default function Sidebar({ compact = false, onLogout }: Props) {
  const { user } = useAuth()

  return (
    <nav className={`rail${compact ? ' rail--compact' : ''}`} aria-label="Main navigation">
      <div className="rail-brand">
        <img className="rail-logo" src="/genomix-mark.png" alt="" aria-hidden="true" />
        <span className="rail-label">Genomix</span>
      </div>

      <NavLink to="/workflows" className={({ isActive }) => `rail-item${isActive ? ' active' : ''}`} title="Workflows">
        {icon('M4 4h6v6H4zM14 14h6v6h-6zM10 7h4a3 3 0 0 1 3 3v4')}
        <span className="rail-label">Workflows</span>
      </NavLink>

      <NavLink to="/uploads" className={({ isActive }) => `rail-item${isActive ? ' active' : ''}`} title="Uploads">
        {icon('M12 16V4m0 0L7 9m5-5 5 5M5 14v5h14v-5')}
        <span className="rail-label">Uploads</span>
      </NavLink>

      <div className="rail-user">
        <span className="avatar" aria-hidden="true">{user?.username.charAt(0).toUpperCase()}</span>
        <span className="rail-label rail-user-name" title={user?.username}>{user?.username}</span>
        <button type="button" className="rail-logout" onClick={onLogout} title="Log out" aria-label="Log out">
          {icon('M9 4H5v16h4M16 8l4 4-4 4M20 12H9')}
        </button>
      </div>
    </nav>
  )
}
