import SearchPanel from '../../features/search/SearchPanel'
import WorkflowListPanel from '../../features/workflows/components/WorkflowListPanel'

export type PanelId = 'search' | 'workflows' | null

export default function SidePanel({ active }: { active: PanelId }) {
  if (!active) return null // collapsed
  return (
    <aside className="side-panel">
      {active === 'search' ? <SearchPanel /> : <WorkflowListPanel />}
    </aside>
  )
}
