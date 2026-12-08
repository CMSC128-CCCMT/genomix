import { useNavigate } from 'react-router-dom'

// Static cards for now. Real data comes from GET /workflows later.
// Keep ids and names in sync with SAMPLE in WorkflowListPanel.
const SAMPLE = [
  { id: 'workflow-1', name: 'Workflow 1' },
  { id: 'workflow-2', name: 'Workflow 2' },
]

export default function WorkflowsIndexPage() {
  const navigate = useNavigate()

  return (
    <div className="cards">
      {SAMPLE.map((w) => (
        <article className="wf-card" key={w.id}>
          <h2>{w.name}</h2>
          <div className="wf-preview" aria-hidden="true" />
          <button
            type="button" className="wf-edit"
            onClick={() => navigate(`/workflows/${w.id}`, { state: { name: w.name } })}
          >Edit</button>
        </article>
      ))}
    </div>
  )
}