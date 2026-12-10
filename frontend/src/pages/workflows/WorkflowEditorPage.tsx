import { useCallback, useContext, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { Link, useBlocker, useLocation, useParams } from 'react-router-dom'
import {
  ReactFlowProvider, useEdgesState, useNodesState,
  type Connection, type Edge, type NodeChange,
} from '@xyflow/react'
import '@xyflow/react/dist/style.css'
import '../../features/workflows/components/editor/editor.css'
import { useAuth } from '../../auth/useAuth'
import { api } from '../../api/client'
import { useInputUploads } from '../../features/workflows/components/editor/useInputUploads'
import EditorCanvas from '../../features/workflows/components/editor/EditorCanvas'
import FilesPanel from '../../features/workflows/components/editor/FilesPanel'
import ToolkitPanel from '../../features/workflows/components/editor/ToolkitPanel'
import RunPanel from '../../features/workflows/components/editor/RunPanel'
import { EditorActionsContext } from '../../features/workflows/components/editor/EditorContext'
import { WorkflowUnsavedContext } from '../../features/workflows/WorkflowUnsavedContext'
import { fileMatchesFormats, formatList, formatsCompatible } from '../../features/workflows/components/editor/formats'
import { loadWorkflow, saveWorkflow as saveMockWorkflow, serialize } from '../../features/workflows/components/editor/mockStore'
import { listTools } from '../../features/workflows/components/editor/toolApi'
import {
  loadWorkflow as loadWorkflowFromApi,
  saveWorkflow as saveWorkflowToApi,
} from '../../features/workflows/components/editor/saveWorkflow'
import {
  isInput, isTool,
  type DragPayload, type FlowNode, type InputNodeData, type OutputFile, type ToolDef,
} from '../../features/workflows/components/editor/types'

type Toast = { msg: string; kind: 'error' | 'info' }

function reaches(edges: Edge[], from: string, to: string): boolean {
  const seen = new Set<string>()
  const stack = [from]
  while (stack.length) {
    const cur = stack.pop()!
    if (cur === to) return true
    if (seen.has(cur)) continue
    seen.add(cur)
    edges.filter((e) => e.source === cur).forEach((e) => stack.push(e.target))
  }
  return false
}

function defaultRunDir() {
  const d = new Date()
  const mm = String(d.getMonth() + 1).padStart(2, '0')
  const dd = String(d.getDate()).padStart(2, '0')
  return `run-${mm}${dd}${d.getFullYear()}-${Math.floor(100 + Math.random() * 900)}`
}

function Editor({ workflowId, defaultName }: { workflowId: string; defaultName?: string }) {
  const initial = useMemo(() => loadWorkflow(workflowId), [workflowId])
  const [name, setName] = useState(initial?.name ?? defaultName ?? 'Unnamed Workflow')
  const [nodes, setNodes, onNodesChange] = useNodesState<FlowNode>(initial?.nodes ?? [])
  const [edges, setEdges, onEdgesChange] = useEdgesState<Edge>(initial?.edges ?? [])
  const [settingsId, setSettingsId] = useState<string | null>(null)
  const { user } = useAuth()
  const {
    uploads,
    startUpload,
    retryUpload,
    removeUpload,
    restoreWorkflowFiles,
    remapNodeIDs,
  } = useInputUploads(workflowId, user!.userID)
  const [outputs, setOutputs] = useState<OutputFile[]>([])
  const [running, setRunning] = useState(false)
  const [tools, setTools] = useState<ToolDef[]>([])
  const [saving, setSaving] = useState(false)
  const [loadingWorkflow, setLoadingWorkflow] = useState(true)
  const [runDir, setRunDir] = useState(defaultRunDir)
  const [toast, setToast] = useState<Toast | null>(null)
  const toastTimer = useRef<number | undefined>(undefined)
  const stepCounter = useRef(Math.max(0, ...(initial?.nodes ?? []).map((n) => n.data.step)))

  const snapshot = useMemo(() => JSON.stringify(serialize(name, nodes, edges)), [name, nodes, edges])
  const [savedSnapshot, setSavedSnapshot] = useState(snapshot)
  const dirty = snapshot !== savedSnapshot
  const workflowUnsaved = useContext(WorkflowUnsavedContext)
  const setWorkflowUnsaved = workflowUnsaved.setUnsaved
  const blocker = useBlocker(dirty && !workflowUnsaved.allowLogout)
  const leaveDialog = useRef<HTMLDialogElement>(null)
  const keepEditing = () => {
    if (blocker.state === 'blocked') blocker.reset()
  }
  const leaveWithoutSaving = () => {
    if (blocker.state === 'blocked') blocker.proceed()
  }

  const uploading = Object.values(uploads).some((u) => u.status === 'uploading')

  useLayoutEffect(() => {
    setWorkflowUnsaved(dirty || uploading)
  }, [dirty, uploading, setWorkflowUnsaved])

  useEffect(() => {
    const dialog = leaveDialog.current
    if (!dialog) return
    if (blocker.state === 'blocked' && !dialog.open) dialog.showModal()
    else if (blocker.state !== 'blocked' && dialog.open) dialog.close()
  }, [blocker.state])

  useEffect(() => {
    if (!dirty && !uploading) return
    const warn = (e: BeforeUnloadEvent) => {
      e.preventDefault()
      e.returnValue = ''
    }
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [dirty, uploading])

  const notify = useCallback((msg: string, kind: Toast['kind'] = 'error') => {
    setToast({ msg, kind })
    window.clearTimeout(toastTimer.current)
    toastTimer.current = window.setTimeout(() => setToast(null), 3500)
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    void listTools(controller.signal)
      .then((loadedTools) => {
        if (!controller.signal.aborted) setTools(loadedTools)
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          notify(error instanceof Error ? error.message : 'Could not load tools.')
        }
      })

    return () => controller.abort()
  }, [notify])

  const hasInstallingTool = tools.some((tool) => tool.status === 'INSTALLING')
  useEffect(() => {
    if (!hasInstallingTool) return

    const controller = new AbortController()
    const interval = window.setInterval(() => {
      void listTools(controller.signal)
        .then((loadedTools) => {
          if (!controller.signal.aborted) setTools(loadedTools)
        })
        .catch((error: unknown) => {
          if (!controller.signal.aborted) {
            notify(error instanceof Error ? error.message : 'Could not refresh tool status.')
          }
        })
    }, 4000)

    return () => {
      controller.abort()
      window.clearInterval(interval)
    }
  }, [hasInstallingTool, notify])

  useEffect(() => {
    const controller = new AbortController()

    void loadWorkflowFromApi(workflowId, controller.signal)
      .then(async (workflow) => {
        if (!workflow || controller.signal.aborted) return

        setName(workflow.name)
        setNodes(workflow.nodes)
        setEdges(workflow.edges)
        saveMockWorkflow(workflowId, workflow)
        setSavedSnapshot(JSON.stringify(serialize(workflow.name, workflow.nodes, workflow.edges)))

        const files = workflow.nodes.flatMap((node) =>
          isInput(node) && node.data.fileID
            ? [{ nodeID: node.id, fileID: node.data.fileID }]
            : [],
        )
        if (files.length > 0) {
          try {
            await restoreWorkflowFiles(files, controller.signal)
          } catch (error) {
            if (!controller.signal.aborted) {
              notify(error instanceof Error
                ? `Workflow loaded, but an input file could not be restored: ${error.message}`
                : 'Workflow loaded, but an input file could not be restored.')
            }
          }
        }
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          notify(error instanceof Error ? error.message : 'Could not load workflow.')
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoadingWorkflow(false)
      })

    return () => controller.abort()
  }, [
    workflowId,
    notify,
    restoreWorkflowFiles,
    setEdges,
    setNodes,
  ])

  const getTool = useCallback(
    (toolId: string) => tools.find((tool) => tool.toolID === toolId),
    [tools],
  )
  const outputFormats = useCallback((node: FlowNode | undefined, handle: string): string[] => {
    if (!node) return []
    if (isInput(node)) return node.data.formats
    return getTool(node.data.toolId)?.outputs.find((port) => port.id === handle)?.formats ?? []
  }, [getTool])
  const inputFormats = useCallback((node: FlowNode | undefined, handle: string): string[] =>
    node && isTool(node)
      ? getTool(node.data.toolId)?.inputs.find((port) => port.id === handle)?.formats ?? []
      : [], [getTool])

  /* ---------- connecting ---------- */
  const onConnect = useCallback((c: Connection) => {
    const { source, target, sourceHandle, targetHandle } = c
    if (!source || !target || !sourceHandle || !targetHandle) return
    if (source === target) return notify("A node can't connect to itself.")

    const src = nodes.find((n) => n.id === source)
    const tgt = nodes.find((n) => n.id === target)
    if (!src || !tgt || !isTool(tgt)) return
    const tool = getTool(tgt.data.toolId)
    const port = tool?.inputs.find((p) => p.id === targetHandle)
    if (!tool || !port) return

    if (edges.some((e) => e.target === target && e.targetHandle === targetHandle))
      return notify(`"${port.label}" on ${tool.name} already has a connection.`)

    const provided = outputFormats(src, sourceHandle)
    if (!formatsCompatible(provided, port.formats))
      return notify(`Invalid connection: ${tool.name} accepts ${formatList(port.formats)}, but this output is ${formatList(provided)}.`)

    if (reaches(edges, target, source)) return notify('That connection would create a loop.')

    setEdges((es) => [...es, { id: `e-${crypto.randomUUID()}`, source, sourceHandle, target, targetHandle }])
  }, [nodes, edges, notify, setEdges, getTool, outputFormats])

  /* ---------- node actions ---------- */
  const addNode = useCallback((p: DragPayload, position: { x: number; y: number }) => {
    const step = ++stepCounter.current
    const id = crypto.randomUUID()
    const node: FlowNode = p.kind === 'input'
      ? { id, type: 'inputDataset', position, data: { step, label: 'Input Dataset', formats: [], annotation: '' } }
      : { id, type: 'tool', position, data: { step, toolId: p.toolId, checkedOutputs: [] } }
    setNodes((ns) => [...ns, node])
  }, [setNodes])

  const setFile = useCallback((id: string, f: File | null) => {
    if (f) startUpload(id, f)
    else removeUpload(id)
  }, [startUpload, removeUpload])

  // Backspace/Delete removes nodes through here, not through actions.removeNode.
  const handleNodesChange = useCallback((changes: NodeChange<FlowNode>[]) => {
    for (const c of changes) if (c.type === 'remove') removeUpload(c.id)
    onNodesChange(changes)
  }, [onNodesChange, removeUpload])

  const actions = useMemo(() => ({
    tools,
    openSettings: setSettingsId,
    removeNode: (id: string) => {
      setNodes((ns) => ns.filter((n) => n.id !== id))
      setEdges((es) => es.filter((e) => e.source !== id && e.target !== id))
      setFile(id, null)
      setSettingsId((cur) => (cur === id ? null : cur))
    },
    toggleOutput: (id: string, portId: string) =>
      setNodes((ns) => ns.map((n) => {
        if (n.id !== id || !isTool(n)) return n
        const has = n.data.checkedOutputs.includes(portId)
        const checkedOutputs = has ? n.data.checkedOutputs.filter((x) => x !== portId) : [...n.data.checkedOutputs, portId]
        return { ...n, data: { ...n.data, checkedOutputs } }
      })),
  }), [tools, setNodes, setEdges, setFile])

  const updateInput = (id: string, patch: Partial<InputNodeData>) => {
    setNodes((ns) => ns.map((n) => (n.id === id && isInput(n) ? { ...n, data: { ...n.data, ...patch } } : n)))
    if (!patch.formats) return
    const formats = patch.formats
    // changing formats can invalidate existing connections and the uploaded file
    const bad = edges.filter((e) =>
      e.source === id && !formatsCompatible(formats, inputFormats(nodes.find((n) => n.id === e.target), e.targetHandle ?? '')))
    if (bad.length) {
      setEdges((es) => es.filter((e) => !bad.includes(e)))
      notify(`Removed ${bad.length} connection(s) that no longer match the new formats.`)
    }
    const fileName = uploads[id]?.fileName
    if (fileName && !fileMatchesFormats(fileName, formats)) {
      setFile(id, null)
      notify(`"${fileName}" was removed because it doesn't match the new formats.`)
    }
  }

  /* ---------- save / run ---------- */
  const save = async () => {
    if (saving) return

    setSaving(true)
    try {
      const fileIDsByNodeID = Object.fromEntries(
        Object.entries(uploads).map(([nodeID, upload]) => [nodeID, upload.fileID]),
      )
      const saved = await saveWorkflowToApi(workflowId, name, nodes, edges, fileIDsByNodeID)
      const nodeIDs = Object.fromEntries(
        saved.nodes.map((node) => [node.clientID, node.workflowNodeID]),
      )
      const savedNodes = nodes.map((node) => ({
        ...node,
        id: nodeIDs[node.id] ?? node.id,
      }))
      const savedEdges = edges.map((edge) => ({
        ...edge,
        source: nodeIDs[edge.source] ?? edge.source,
        target: nodeIDs[edge.target] ?? edge.target,
      }))

      remapNodeIDs(nodeIDs)
      setNodes(savedNodes)
      setEdges(savedEdges)
      setSettingsId((current) => current ? nodeIDs[current] ?? current : null)
      const savedGraph = serialize(name, savedNodes, savedEdges)
      saveMockWorkflow(workflowId, savedGraph)
      setSavedSnapshot(JSON.stringify(savedGraph))
      notify('Workflow saved to the server.', 'info')
    } catch (error) {
      notify(error instanceof Error ? error.message : 'Could not save workflow.')
    } finally {
      setSaving(false)
    }
  }

  const run = async () => {
    if (running) return
    const inputNodes = nodes.filter(isInput)
    const toolNodes = nodes.filter(isTool)
    if (!/^[\w.-]+$/.test(runDir)) return notify('Run directory name can only use letters, numbers, dots, dashes and underscores.')
    if (toolNodes.length === 0) return notify('Add at least one tool before running.')
    for (const n of inputNodes) {
      const upload = uploads[n.id]
      if (!upload) return notify(`Add a file for ${n.data.step}: ${n.data.label}.`)
      if (upload.status !== 'done') return notify(`${n.data.step}: ${n.data.label} hasn't finished uploading.`)
    }
    for (const n of toolNodes) {
      const tool = getTool(n.data.toolId)
      if (!tool || tool.status !== 'INSTALLED') {
        return notify(`${tool?.name ?? 'A tool'} is not installed yet.`)
      }
      for (const p of tool?.inputs ?? [])
        if (!edges.some((e) => e.target === n.id && e.targetHandle === p.id))
          return notify(`${tool?.name}: "${p.label}" isn't connected.`)
    }
    setRunning(true)
    setOutputs([])
    try {
      const saved = await saveWorkflowToApi(workflowId, name, nodes, edges,
        Object.fromEntries(Object.entries(uploads).map(([id, upload]) => [id, upload.fileID])))
      const queued = await api<{ pipelineRunID: string }>('/api/jobs/run_pipeline', {
        method: 'POST',
        body: JSON.stringify({ workflowID: saved.workflowID, requesterID: user!.userID }),
      })
      notify('Pipeline queued; waiting for the tool to finish.', 'info')
      let status = 'QUEUED'
      for (let attempt = 0; attempt < 300; attempt++) {
        await new Promise((resolve) => window.setTimeout(resolve, 2000))
        const run = await api<{ status: string; errorMessage?: string }>(
          `/api/jobs/run_pipeline/${queued.pipelineRunID}`)
        status = run.status
        if (status === 'FINISHED' || status === 'FAILED') {
          if (status === 'FAILED') throw new Error(run.errorMessage || 'Pipeline failed.')
          break
        }
      }
      if (status !== 'FINISHED') throw new Error('Pipeline is taking too long. Check its status in the backend.')
      const apiBase = import.meta.env.VITE_API_URL ?? 'http://localhost:5000'
      const files = await api<Array<{ fileID: string; originalFileName: string }>>(
        `/api/jobs/run_pipeline/${queued.pipelineRunID}/outputs`)
      setOutputs(files.map((file) => ({
        id: file.fileID,
        name: file.originalFileName,
        path: file.originalFileName,
        downloadUrl: `${apiBase}/api/files/${file.fileID}/download`,
      })))
      notify(`Real run finished: ${files.length} output file(s).`, 'info')
    } catch (error) {
      notify(error instanceof Error ? error.message : 'Pipeline run failed.')
    } finally {
      setRunning(false)
    }
  }

  const inputNodes = nodes.filter(isInput)
  const settingsNode = inputNodes.find((n) => n.id === settingsId) ?? null

  return (
    <EditorActionsContext.Provider value={actions}>
      <div className="wf-editor">
        <aside className="wf-left">
          <FilesPanel
            inputNodes={inputNodes} uploads={uploads}
            onFile={setFile} onRetry={retryUpload} onReject={notify} outputs={outputs}
          />
        </aside>

        <section className="wf-center">
          <header className="wf-bar">
            <div className="wf-bar-start">
              <Link to="/workflows" className="wf-back" aria-label="Back to workflow selection">
                <span aria-hidden="true">←</span> Workflows
              </Link>
              <label className="wf-name">
                <input value={name} onChange={(e) => setName(e.target.value)} aria-label="Workflow name" />
                {dirty && <span className="wf-unsaved" aria-live="polite">Unsaved changes</span>}
                <span aria-hidden>✎</span>
              </label>
            </div>
            <button className="wf-save" onClick={save} disabled={saving || loadingWorkflow}>
              {loadingWorkflow ? 'Loading…' : saving ? 'Saving…' : 'Save'}
            </button>
          </header>
          <EditorCanvas
            nodes={nodes} edges={edges}
            onNodesChange={handleNodesChange} onEdgesChange={onEdgesChange}
            onConnect={onConnect} onAddNode={addNode}
            settingsNode={settingsNode} onUpdateInput={updateInput}
            onCloseSettings={() => setSettingsId(null)}
            toast={toast}
          />
        </section>

        <aside className="wf-right">
          <ToolkitPanel
            tools={tools}
            onToolCreated={(tool) => setTools((current) => [...current.filter((item) => item.toolID !== tool.toolID), tool])}
            onToolUpdated={(updatedTool) => setTools((current) => current.map((tool) => tool.toolID === updatedTool.toolID ? updatedTool : tool))}
          />
            <RunPanel runDir={runDir} onRunDir={setRunDir} onRun={run} running={running} />
        </aside>
        <dialog
          ref={leaveDialog}
          className="wf-leave-dialog"
          aria-labelledby="wf-leave-title"
          aria-describedby="wf-leave-message"
          onCancel={(event) => {
            event.preventDefault()
            keepEditing()
          }}
        >
          <h2 id="wf-leave-title">Leave without saving?</h2>
          <p id="wf-leave-message">Your workflow changes haven’t been saved. If you leave now, you’ll lose them.</p>
          <div className="wf-leave-actions">
            <button type="button" className="wf-leave-stay" autoFocus onClick={keepEditing}>Keep editing</button>
            <button type="button" className="wf-leave-discard" onClick={leaveWithoutSaving}>Leave without saving</button>
          </div>
        </dialog>
      </div>
    </EditorActionsContext.Provider>
  )
}

export default function WorkflowEditorPage() {
  const { workflowId = 'new' } = useParams()
  const defaultName = (useLocation().state as { name?: string } | null)?.name
  return (
    <ReactFlowProvider>
      <Editor key={workflowId} workflowId={workflowId} defaultName={defaultName} />
    </ReactFlowProvider>
  )
}
