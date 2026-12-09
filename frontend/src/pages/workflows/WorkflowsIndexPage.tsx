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
      {/* Blank workflow first, like "Blank document" in Google Docs.
          Same behavior as the "+" in WorkflowListPanel: a fresh id per workflow. */}
      <article className="wf-card wf-card-new">
        <button
          type="button"
          className="wf-new"
          aria-label="Create a blank workflow"
          onClick={() => navigate(`/workflows/${crypto.randomUUID()}`)}
        >
          <span className="wf-new-plus" aria-hidden="true">+</span>
        </button>
        <div className="wf-card-foot"><h2>Blank workflow</h2></div>
      </article>

      {SAMPLE.map((w) => (
        <article className="wf-card" key={w.id}>
          <div className="wf-preview" aria-hidden="true" />
          <div className="wf-card-foot">
            <h2 title={w.name}>{w.name}</h2>
            <button
              type="button" className="wf-edit"
              onClick={() => navigate(`/workflows/${w.id}`, { state: { name: w.name } })}
            >Edit</button>
          </div>
        </article>
      ))}
    </div>
  )
}