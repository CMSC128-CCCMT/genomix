import { useEffect, useMemo, useState, type FormEvent } from 'react'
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

const demoUploaderId = '11111111-1111-1111-1111-111111111111'
const uploadChunkSize = 64 * 1024 * 1024

type ApiFile = { fileID: string; originalFileName: string }
type ApiTool = { toolID: string; name: string; imageReference: string; status: string }
type ApiJob = { jobID: string; status: string; exitCode: number; errorMessage: string | null }
type ApiOutput = { fileID: string; outputName: string }

async function api<T>(url: string, options?: RequestInit): Promise<T> {
  const response = await fetch(url, options)
  if (!response.ok) {
    const body = await response.text()
    throw new Error(body || `Request failed (${response.status})`)
  }
  return response.status === 204 ? undefined as T : response.json() as Promise<T>
}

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
  const [workflows] = useState([
    { id: 1, name: 'Workflow 1', tags: 'Tags', starred: false },
    { id: 2, name: 'Workflow 2', tags: 'Tags', starred: false },
  ])
  const [selectedWorkflowId, setSelectedWorkflowId] = useState<number | null>(1)
  const [files, setFiles] = useState<ApiFile[]>([])
  const [tools, setTools] = useState<ApiTool[]>([])
  const [selectedFileId, setSelectedFileId] = useState('')
  const [uploadMessage, setUploadMessage] = useState('')
  const [apiMessage, setApiMessage] = useState('')
  const [uploading, setUploading] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [activeJobId, setActiveJobId] = useState('')
  const [job, setJob] = useState<ApiJob | null>(null)
  const [outputs, setOutputs] = useState<ApiOutput[]>([])

  useEffect(() => {
    Promise.all([api<ApiFile[]>('/api/files'), api<ApiTool[]>('/api/tools')])
      .then(([loadedFiles, loadedTools]) => {
        setFiles(loadedFiles)
        setTools(loadedTools)
        setSelectedFileId(loadedFiles[0]?.fileID ?? '')
      })
      .catch((error: Error) => setApiMessage(error.message))
  }, [])

  useEffect(() => {
    if (!activeJobId) return
    let stopped = false
    let timer: ReturnType<typeof setTimeout> | undefined
    const poll = async () => {
      try {
        const currentJob = await api<ApiJob>(`/api/jobs/${activeJobId}`)
        if (stopped) return
        setJob(currentJob)
        if (currentJob.status === 'FINISHED' || currentJob.status === 'FAILED') {
          setOutputs(await api<ApiOutput[]>(`/api/jobs/${activeJobId}/outputs`))
          return
        }
      } catch (error) {
        if (!stopped) setRunMessage(error instanceof Error ? error.message : 'Could not check job status.')
      }
      if (!stopped) timer = setTimeout(poll, 2000)
    }
    void poll()
    return () => { stopped = true; clearTimeout(timer) }
  }, [activeJobId])

  async function uploadFile(file: File) {
    setUploading(true)
    setUploadMessage(`Uploading ${file.name}…`)
    try {
      const sessions = await api<Array<{ uploadID: string; uploaderID: string; originalFileName: string; fileSize: number; expiredAt: string | null; status: string }>>('/api/files/uploads')
      const existingSession = sessions.find(item =>
        item.uploaderID === demoUploaderId &&
        item.originalFileName === file.name &&
        item.fileSize === file.size &&
        item.status === 'ACTIVE' &&
        (!item.expiredAt || Date.parse(item.expiredAt) > Date.now()),
      )
      const session = existingSession
        ? { uploadID: existingSession.uploadID, chunkSize: uploadChunkSize, chunkCount: Math.ceil(file.size / uploadChunkSize) }
        : await api<{ uploadID: string; chunkCount: number; chunkSize: number }>(
          '/api/files/uploads',
          { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ UploaderID: demoUploaderId, FileName: file.name, FileSize: file.size }) },
        )
      const missing = await api<{ missingChunks: number[] }>(`/api/files/uploads/${session.uploadID}/missing-chunks?uploaderId=${demoUploaderId}`)
      for (const index of missing.missingChunks) {
        const start = index * session.chunkSize
        const chunk = file.slice(start, Math.min(start + session.chunkSize, file.size))
        await api<void>(`/api/files/uploads/${session.uploadID}/chunks/${index}?uploaderId=${demoUploaderId}`, {
          method: 'PUT', headers: { 'Content-Type': 'application/octet-stream' }, body: chunk,
        })
      }
      const uploaded = await api<ApiFile>(`/api/files/uploads/${session.uploadID}/complete?uploaderId=${demoUploaderId}`, { method: 'POST' })
      setFiles(current => [uploaded, ...current])
      setSelectedFileId(uploaded.fileID)
      setUploadMessage(`Uploaded ${uploaded.originalFileName}.`)
    } catch (error) {
      setUploadMessage(error instanceof Error ? error.message : 'Upload failed.')
    } finally {
      setUploading(false)
    }
  }

  async function runFastQc() {
    const selectedFile = files.find(file => file.fileID === selectedFileId)
    const fastQc = tools.find(tool => tool.imageReference.toLowerCase().includes('fastqc'))
    if (!selectedFile || !fastQc) {
      setRunMessage(!selectedFile ? 'Upload or select an input file first.' : 'No FastQC tool is configured in the API.')
      return
    }

    setSubmitting(true)
    setRunMessage('Submitting FastQC job…')
    setJob(null)
    setOutputs([])
    try {
      const created = await api<{ jobID: string }>('/api/jobs', {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ RequesterID: demoUploaderId, ToolID: fastQc.toolID, Arguments: '', Parameters: {}, InputFileID: selectedFile.fileID }),
      })
      setActiveJobId(created.jobID)
      setRunMessage(`Job ${created.jobID} queued.`)
    } catch (error) {
      setRunMessage(error instanceof Error ? error.message : 'Could not submit job.')
    } finally {
      setSubmitting(false)
    }
  }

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
        <section className="upload-panel">
          <h2>Input file</h2>
          <input
            aria-label="Upload FASTQ file"
            type="file"
            accept=".fastq,.fastq.gz,.fq,.fq.gz"
            disabled={uploading}
            onChange={(event) => {
              const file = event.currentTarget.files?.[0]
              if (file) void uploadFile(file)
              event.currentTarget.value = ''
            }}
          />
          <label htmlFor="input-file-select">Choose uploaded file</label>
          <select id="input-file-select" value={selectedFileId} onChange={event => setSelectedFileId(event.target.value)}>
            <option value="">Select a file</option>
            {files.map(file => <option key={file.fileID} value={file.fileID}>{file.originalFileName}</option>)}
          </select>
          <p role="status">{uploadMessage || apiMessage}</p>
        </section>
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
            disabled={submitting || uploading}
            onClick={() => void runFastQc()}
          >
            ▶ Run Pipeline
          </button>
          <p role="status">{job ? `FastQC ${job.status.toLowerCase()}${job.status === 'FINISHED' ? ` (exit ${job.exitCode})` : ''}` : runMessage}</p>
          {job?.status === 'FAILED' && <p>{job.errorMessage || `Exited with code ${job.exitCode}.`}</p>}
          {outputs.map(output => (
            <a key={output.fileID} href={`/api/jobs/${job?.jobID}/outputs/${output.fileID}`} download={output.outputName}>{output.outputName}</a>
          ))}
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
