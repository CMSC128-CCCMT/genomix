import { useNavigate } from 'react-router-dom'

// Static list for now. Real data comes from GET /workflows later.
const SAMPLE = [
  { id: 'workflow-1', name: 'Workflow 1' },
  { id: 'workflow-2', name: 'Workflow 2' },
]

export default function WorkflowListPanel() {
  const navigate = useNavigate()

  return (
    <>
      <div className="panel-head">
        <h2>Workflows</h2>
        {/* Later: POST /workflows, then navigate to the returned id */}
        <button
          type="button" className="icon-btn" aria-label="New workflow"
          onClick={() => navigate(`/workflows/${crypto.randomUUID()}`)}
        >+</button>
      </div>
      <input className="panel-search" placeholder="Search workflows…" aria-label="Search workflows" />
      <ul className="wf-list">
        {SAMPLE.map((w) => (
          <li key={w.id}>
            <strong>{w.name}</strong>
            <span className="wf-tags">Tags</span>
            <button
              type="button" className="wf-edit"
              onClick={() => navigate(`/workflows/${w.id}`, { state: { name: w.name } })}
            >Edit</button>
          </li>
        ))}
      </ul>
    </>
  )
}