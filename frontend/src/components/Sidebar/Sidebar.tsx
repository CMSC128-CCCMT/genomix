import type { ReactNode } from 'react'
import { useAuth } from '../../auth/useAuth'
import type { PanelId } from '../SidePanel/SidePanel'

type Item = 'search' | 'workflows' | 'exit'

interface Props {
  activePanel: PanelId
  onSelect: (item: Item) => void
}

const icon = (d: string) => (
  <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor"
       strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d={d} />
  </svg>
)

const ITEMS: { id: Item; label: string; icon: ReactNode }[] = [
  { id: 'search', label: 'Search', icon: icon('M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14zM21 21l-4.3-4.3') },
  { id: 'workflows', label: 'Workflows', icon: icon('M4 4h6v6H4zM14 14h6v6h-6zM10 7h4a3 3 0 0 1 3 3v4') },
  { id: 'exit', label: 'Exit', icon: icon('M9 4H5v16h4M16 8l4 4-4 4M20 12H9') },
]

export default function Sidebar({ activePanel, onSelect }: Props) {
  const { user, logout } = useAuth()
  return (
    <nav className="rail" aria-label="Main">
      {ITEMS.map((it) => (
        <button
          key={it.id}
          type="button"
          className={`rail-item${activePanel === it.id ? ' active' : ''}`}
          onClick={() => onSelect(it.id)}
        >
          {it.icon}
          <span>{it.label}</span>
        </button>
      ))}
      <button type="button" className="avatar" onClick={logout} title={`Log out ${user?.username ?? ''}`}>
        {user?.username.charAt(0).toUpperCase()}
      </button>
    </nav>
  )
}
