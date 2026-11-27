import { useMemo, useState, type FormEvent } from 'react'
import './App.css'
import { Navigate, Route, Routes, useNavigate, useSearchParams } from 'react-router-dom'
import type { DragEvent } from 'react'
import {
  addEdge,
  Background,
  BackgroundVariant,
  Controls,
  ReactFlow,
  useEdgesState,
  useNodesState,
  type Connection,
  type Edge,
  type Node,
  type ReactFlowInstance,
} from '@xyflow/react'
import '@xyflow/react/dist/style.css'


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

function WorkflowCanvas() {
  const initialNodes: Node[] = [
    {
      id: 'input',
      type: 'input',
      position: { x: 70, y: 100 },
      data: { label: 'Input' },
    },
    {
      id: 'fastqc',
      position: { x: 300, y: 100 },
      data: { label: 'FastQC' },
    },
  ]

  const initialEdges: Edge[] = [
    { id: 'input-fastqc', source: 'input', target: 'fastqc' },
  ]

  const [nodes, setNodes, onNodesChange] = useNodesState(initialNodes)
  const [edges, setEdges, onEdgesChange] = useEdgesState(initialEdges)
  const [flowInstance, setFlowInstance] =
    useState<ReactFlowInstance | null>(null)

  function handleDrop(event: DragEvent<HTMLDivElement>) {
    event.preventDefault()

    const toolName = event.dataTransfer.getData('application/reactflow')
    if (!toolName || !flowInstance) return

    const position = flowInstance.screenToFlowPosition({
      x: event.clientX,
      y: event.clientY,
    })

    setNodes((currentNodes) => [
      ...currentNodes,
      {
        id: `${toolName}-${Date.now()}`,
        position,
        data: { label: toolName },
      },
    ])
  }

  return (
    <div
      className="workflow-canvas"
      onDrop={handleDrop}
      onDragOver={(event) => {
        event.preventDefault()
        event.dataTransfer.dropEffect = 'move'
      }}
    >
      <ReactFlow
        nodes={nodes}
        edges={edges}
        onNodesChange={onNodesChange}
        onEdgesChange={onEdgesChange}
        onConnect={(connection: Connection) =>
          setEdges((currentEdges) => addEdge(connection, currentEdges))
        }
        onInit={setFlowInstance}
        fitView
      >

        <Background variant={BackgroundVariant.Lines}
          gap={24}
          color="#efbcbc"/>
              
        <Controls />
      </ReactFlow>
    </div>
  )
}



function EditorPage() {
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const workflowName = searchParams.get('name') ?? 'Unnamed Workflow'
  const [toolSearch, setToolSearch] = useState('')
  const [runDirectory, setRunDirectory] = useState('run-10292026-311')
  const [runMessage, setRunMessage] = useState('')
  const [workflowSearch, setWorkflowSearch] = useState('')
  const [workflows, setWorkflows] = useState([
    { id: 1, name: 'Workflow 1', tags: 'Tags', starred: false },
    { id: 2, name: 'Workflow 2', tags: 'Tags', starred: false },
  ])
  const [selectedWorkflowId, setSelectedWorkflowId] = useState<number | null>(1)

  const filteredWorkflows = workflows.filter((workflow) =>
    workflow.name.toLowerCase().includes(workflowSearch.trim().toLowerCase()),
  )

  const toolGroups = [
    { name: 'Input', tools: ['Input'] },
    { name: 'Quality Control', tools: ['FastQC', 'MultiQC'] },
    { name: 'Read Processing', tools: [] },
    { name: 'Annotation', tools: [] },
    { name: 'Assembly', tools: [] },
  ]

  const visibleGroups = toolGroups
    .map((group) => ({
      ...group,
      tools: group.tools.filter((tool) =>
        `${tool} ${group.name}`.toLowerCase().includes(toolSearch.trim().toLowerCase()),
      ),
    }))
    .filter((group) => group.tools.length > 0 || !toolSearch.trim())


  const sidebarActions = [
    { id: 'search', label: 'Search', icon: '⌕' },
    { id: 'workflows', label: 'Workflows', icon: '≡' },
    { id: 'report', label: 'Report', icon: '⚑' },
    { id: 'attributes', label: 'Attributes', icon: '⌁' },
    { id: 'notifications', label: 'Notifications', icon: '♙' },

    ]

  return (
    <main className="editor-layout">
      <aside className="editor-files">
        <nav className="sidebar-icon-rail">
          {sidebarActions.map((action) => (
          <button
            className="sidebar-action"
            type="button"
            key={action.id}
            aria-label={action.label}
          >
            <span className="sidebar-action-icon" aria-hidden="true">
              {action.icon}
            </span>
            <span className="sidebar-action-label">{action.label}</span>
          </button>
        ))}
        </nav>

        <section className="sidebar-workflows">
          <header className="sidebar-header">
            <h2>Workflows</h2>
            <button type="button" aria-label="Add workflow">+</button>
          </header>

          <input 
            className="sidebar-search"
            aria-label="Search workflows"
            placeholder="Search"
            value={workflowSearch}
            onChange={(event) => setWorkflowSearch(event.target.value)} 
            />

          <div className="workflow-list">
            {filteredWorkflows.map((workflow) => (
              <article
                className={`workflow-item ${
                  selectedWorkflowId === workflow.id ? 'is-selected' : ''
                }`}
                key={workflow.id}
                onClick={() => setSelectedWorkflowId(workflow.id)}
                >
                  <div className="workflow-item-row">
                    <strong>{workflow.name}</strong>
                    <button type="button" aria-label={`Star ${workflow.name}`}>
                      ☆
                    </button>
                  </div>

                  <div className="workflow-item-row">
                    <button type="button">{workflow.tags}</button>
                    <button type="button" aria-label={`Edit ${workflow.name}`}>
                      Edit
                    </button>
                  </div>
              </article>
            ))}
          </div>
        </section>
      </aside>
      <section className="editor-workspace">
        <header className="editor-header">
          <button type="button" onClick={() => navigate('/')}>
            ← Back to workflows
          </button>
          <h1>{workflowName}</h1>
        </header>
        <div className="editor-tabs">
            <button className="editor-tab is-active" type="button">
              Workflow
            </button>
            <button className="new-tab" type="button" aria-label="Add tab">
              +
            </button>
        </div>
        <WorkflowCanvas />
      </section>

      <aside className="editor-tools">
        <h2>Tools</h2>

        <input
          className="tool-search"
          aria-label="Search tools"
          placeholder="Search tools..."
          value={toolSearch}
          onChange={(event) => setToolSearch(event.target.value)}
        />

        <div className="tool-groups">
          {visibleGroups.map((group) => (
            <details className="tool-group" key={group.name} open>
              <summary>{group.name}</summary>
              {group.tools.map((tool) => (
                <button
                  className="tool-item"
                  key={tool}
                  type="button"
                  draggable
                  onDragStart={(event) => {
                    event.dataTransfer.setData('application/reactflow', tool)
                    event.dataTransfer.effectAllowed = 'move'
                  }}
                >
                  {tool}
                </button>
              ))}
            </details>
          ))}
        </div>

        <section className="run-panel">
          <label htmlFor="run-directory">Run Directory Name</label>
          <input
            id="run-directory"
            value={runDirectory}
            onChange={(event) => setRunDirectory(event.target.value)}
          />
          <button
            type="button"
            onClick={() => setRunMessage(`Ready to run in “${runDirectory}”.`)}
          >
            ▶ Run Pipeline
          </button>
          <p role="status">{runMessage}</p>
        </section>
      </aside>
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