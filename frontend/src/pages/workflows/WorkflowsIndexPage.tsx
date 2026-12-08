// Static cards for now. Real data comes from GET /workflows later.
const SAMPLE = ['Workflow 1', 'Workflow 2']

export default function WorkflowsIndexPage() {
  return (
    <div className="cards">
      {SAMPLE.map((name) => (
        <article className="wf-card" key={name}>
          <h2>{name}</h2>
          <div className="wf-preview" aria-hidden="true" />
          <button className="wf-edit" type="button" disabled title="Editor comes later">Edit</button>
        </article>
      ))}
    </div>
  )
}
