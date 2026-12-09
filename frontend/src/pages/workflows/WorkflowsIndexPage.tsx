import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { createWorkflow } from '../../features/workflows/components/editor/saveWorkflow'
import WorkflowPreview from '../../features/workflows/components/WorkflowPreview'
import { loadWorkflow } from '../../features/workflows/components/editor/mockStore'

const SAMPLE = [
  { id: 'workflow-1', name: 'Workflow 1' },
  { id: 'workflow-2', name: 'Workflow 2' },
]

export default function WorkflowsIndexPage() {
  const navigate = useNavigate()
  const [query, setQuery] = useState('')
  const [creating, setCreating] = useState(false)
  const [createError, setCreateError] = useState<string | null>(null)
  const q = query.trim().toLowerCase()
  const shown = SAMPLE.filter((workflow) => !q || workflow.name.toLowerCase().includes(q))
  const hasSaved = SAMPLE.some((workflow) => loadWorkflow(workflow.id))

  const createBlankWorkflow = async () => {
    setCreating(true)
    setCreateError(null)
    try {
      const workflow = await createWorkflow('Unnamed Workflow')
      navigate(`/workflows/${workflow.newID}`, { state: { name: workflow.name } })
    } catch (error) {
      setCreateError(error instanceof Error ? error.message : 'Could not create workflow.')
    } finally {
      setCreating(false)
    }
  }

  return (
    <div className="workflows-page">
      <header className="workflows-heading">
        <div className="workflows-heading-copy">
          <p className="workflows-eyebrow">Genomix workspace</p>
          <h1>Your workflows</h1>
          <p>Build and organize your analysis pipelines.</p>
        </div>
        <input
          type="search"
          className="workflows-search"
          placeholder="Search workflows…"
          aria-label="Search workflows"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
        />
      </header>

      {createError && <p role="alert">{createError}</p>}

      {!hasSaved && (
        <aside className="workflow-guide" aria-labelledby="workflow-guide-title">
          <p className="workflows-eyebrow">Getting started</p>
          <h2 id="workflow-guide-title">Build a workflow in a few steps</h2>
          <ol>
            <li><span>1</span><div><strong>Create a workflow</strong><p>Start with a blank workflow card.</p></div></li>
            <li><span>2</span><div><strong>Add input and tools</strong><p>Drag them from the Tools panel onto the canvas.</p></div></li>
            <li><span>3</span><div><strong>Connect the steps</strong><p>Drag between matching ports to define the pipeline.</p></div></li>
            <li><span>4</span><div><strong>Add data and run</strong><p>Upload your input file, choose outputs, then run the workflow.</p></div></li>
          </ol>
        </aside>
      )}

      <section className="workflow-library" aria-label="Workflows">
        <div className="cards">
          <article className="wf-card wf-card-new">
            <button
              type="button"
              className="wf-new"
              aria-label="Create a blank workflow"
              onClick={createBlankWorkflow}
              disabled={creating}
            >
              <span className="wf-new-plus" aria-hidden="true">{creating ? '…' : '+'}</span>
            </button>
            <div className="wf-card-foot"><h2>Blank workflow</h2></div>
          </article>

          {shown.map((workflow) => (
            <article className="wf-card" key={workflow.id}>
              <div className="wf-preview">
                <WorkflowPreview workflowId={workflow.id} name={workflow.name} />
              </div>
              <div className="wf-card-foot">
                <h2 title={workflow.name}>{workflow.name}</h2>
                <button
                  type="button"
                  className="wf-edit"
                  onClick={() => navigate(`/workflows/${workflow.id}`, { state: { name: workflow.name } })}
                >
                  Edit
                </button>
              </div>
            </article>
          ))}
        </div>
        {q && shown.length === 0 && <p className="workflows-none">No workflows match “{query}”.</p>}
      </section>
    </div>
  )
}
