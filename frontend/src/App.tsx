import { useMemo, useState, type FormEvent } from 'react'
import './App.css'
import { Navigate, Route, Routes, useNavigate, useSearchParams } from 'react-router-dom'

type Workflow = {
  id: number
  name: string
  description: string
}

const initialWorkflows: Workflow[] = [
  { id: 1, name: 'Workflow 1', description: 'Example workflow' },
  { id: 2, name: 'Workflow 2', description: 'Example workflow' },
]

function WorkflowPreview() {
  return (
    <div className="workflow-preview" aria-label="Workflow preview">
      <div className="preview-grid">
        <div className="workflow-node input-node">
          <div className="node-heading">▣ Input</div>
          <div className="node-content">
            <span>Input</span><i />
            <span>Output</span><i />
          </div>
        </div>
        <span className="node-connector" aria-hidden="true" />
        <div className="workflow-node quality-node">
          <div className="node-heading">▣ Quality Check</div>
          <div className="node-content">
            <span>FastQC</span><i />
            <span>Output format</span><i />
          </div>
        </div>
      </div>
    </div>
  )
}

function WorkflowDashboard() {
  const navigate = useNavigate()
  const [workflows, setWorkflows] = useState(initialWorkflows)
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [search, setSearch] = useState('')
  const [notice, setNotice] = useState('')

  const filteredWorkflows = useMemo(() => {
    const query = search.trim().toLowerCase()
    return workflows.filter((workflow) =>
      `${workflow.name} ${workflow.description}`.toLowerCase().includes(query),
    )
  }, [search, workflows])

  function createWorkflow(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const workflowName = name.trim()
    if (!workflowName) {
      setNotice('Enter a workflow name first.')
      return
    }

    setWorkflows((current) => [
      ...current,
      {
        id: Date.now(),
        name: workflowName,
        description: description.trim() || 'No description',
      },
    ])
    setName('')
    setDescription('')
    setNotice(`Created “${workflowName}”.`)
  }

  return (
    <main className="dashboard">
      <aside className="sidebar">
        <section className="create-section">
          <h1>Create a workflow</h1>
          <form onSubmit={createWorkflow}>
            <input
              aria-label="Workflow name"
              placeholder="Name"
              value={name}
              onChange={(event) => setName(event.target.value)}
            />
            <textarea
              aria-label="Workflow description"
              placeholder="Description"
              value={description}
              onChange={(event) => setDescription(event.target.value)}
            />
            <button className="create-button" type="submit">Create</button>
            <p className="form-notice" role="status">{notice}</p>
          </form>
        </section>

        <section className="search-section">
          <h2>Search workflows</h2>
          <label className="search-box">
            <span className="search-icon" aria-hidden="true" />
            <input
              aria-label="Search workflows"
              placeholder="Search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
            />
          </label>
        </section>
      </aside>

      <section className="workflow-area" aria-label="Workflows">
        {filteredWorkflows.length > 0 ? (
          <div className="workflow-grid">
            {filteredWorkflows.map((workflow) => (
              <article className="workflow-card" key={workflow.id}>
                <header className="card-header">
                  <div>
                    <h2>{workflow.name}</h2>
                    <p className="card-description">{workflow.description}</p>
                  </div>
                  <button
                    className="info-button"
                    type="button"
                    aria-label={`About ${workflow.name}`}
                    title={workflow.description}
                    onClick={() => setNotice(`${workflow.name}: ${workflow.description}`)}
                  >
                    i
                  </button>
                </header>
                <WorkflowPreview />
                <footer className="card-footer">
                  <button
                    className="edit-button"
                    type="button"
                    onClick={() => navigate(`/editor/${workflow.id}?name=${encodeURIComponent(workflow.name)}`)
                  }
                  >
                    <span aria-hidden="true">✎</span> Edit
                  </button>
                </footer>
              </article>
            ))}
          </div>
        ) : (
          <p className="empty-state">No workflows found. Try another search or create one.</p>
        )}
      </section>
    </main>
  )
}

function EditorPage() {
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const workflowName = searchParams.get('name') ?? 'Unnamed Workflow'

  return (
    <main>
      <button type="button" onClick={() => navigate('/')}>
        ← Back to workflows
      </button>
      <h1>{workflowName}</h1>
      <p>Workflow editor — we’ll build the canvas and tools here next.</p>
    </main>
  )
}

function App() {
  return (
    <Routes>
      <Route path="/" element={<WorkflowDashboard />} />
      <Route path="/editor/:workflowId" element={<EditorPage />} />
      <Route path="*" element={<Navigate to="/" replace />}/>
    </Routes>
  )
}


export default App