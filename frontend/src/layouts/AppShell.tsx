import { useState } from 'react'
import { Outlet, useNavigate } from 'react-router-dom'
import Sidebar from '../components/Sidebar/Sidebar'
import SidePanel, { type PanelId } from '../components/SidePanel/SidePanel'

export default function AppShell() {
  const navigate = useNavigate()
  const [activePanel, setActivePanel] = useState<PanelId>(null) // starts collapsed

  function onSelect(item: 'search' | 'workflows' | 'exit') {
    if (item === 'exit') {
      setActivePanel(null)
      navigate('/')
      return
    }
    if (activePanel === item) {
      setActivePanel(null) // clicking the active item collapses the panel
      return
    }
    setActivePanel(item)
    if (item === 'workflows') navigate('/workflows')
  }

  return (
    <div className="shell">
      <Sidebar activePanel={activePanel} onSelect={onSelect} />
      <SidePanel active={activePanel} />
      <main className="main">
        <Outlet />
      </main>
    </div>
  )
}
