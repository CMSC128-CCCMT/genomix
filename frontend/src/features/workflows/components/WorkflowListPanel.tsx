// Static list for now. Real data comes from GET /workflows later.
const SAMPLE = ['Workflow 1', 'Workflow 2']

export default function WorkflowListPanel() {
  return (
    <>
      <div className="panel-head">
        <h2>Workflows</h2>
        <button type="button" className="icon-btn" aria-label="New workflow" disabled>+</button>
      </div>
      <input className="panel-search" placeholder="Search workflows…" aria-label="Search workflows" />
      <ul className="wf-list">
        {SAMPLE.map((name) => (
          <li key={name}>
            <strong>{name}</strong>
            <span className="wf-tags">Tags</span>
          </li>
        ))}
      </ul>
    </>
  )
}
