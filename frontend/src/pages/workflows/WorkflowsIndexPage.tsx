import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import arrowRightIcon from '../../../assets/arrow-right-square-svgrepo-com.svg'
import trashIcon from '../../../assets/trash-svgrepo-com.svg'
import {
  createWorkflow,
  deleteWorkflow,
  listWorkflows,
  type WorkflowListItem,
} from '../../features/workflows/components/editor/saveWorkflow'
import WorkflowPreview from '../../features/workflows/components/WorkflowPreview'
import { removeWorkflow } from '../../features/workflows/components/editor/mockStore'

export default function WorkflowsIndexPage() {
  const navigate = useNavigate()
  const [query, setQuery] = useState('')
  const [creating, setCreating] = useState(false)
  const [deletingWorkflowID, setDeletingWorkflowID] = useState<string | null>(null)
  const [createError, setCreateError] = useState<string | null>(null)
  const [deleteError, setDeleteError] = useState<string | null>(null)
  const [workflows, setWorkflows] = useState<WorkflowListItem[]>([])
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState<string | null>(null)
  const q = query.trim().toLowerCase()
  const shown = workflows.filter((workflow) => !q || workflow.name.toLowerCase().includes(q))
  const hasSaved = workflows.length > 0

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true)
    setLoadError(null)

    void listWorkflows(controller.signal)
      .then(setWorkflows)
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setLoadError(error instanceof Error ? error.message : 'Could not load workflows.')
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [])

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

  const handleDeleteWorkflow = async (workflow: WorkflowListItem) => {
    if (!window.confirm(`Delete "${workflow.name}"? This cannot be undone.`)) return

    setDeletingWorkflowID(workflow.workflowID)
    setDeleteError(null)
    try {
      await deleteWorkflow(workflow.workflowID)
      removeWorkflow(workflow.workflowID)
      setWorkflows((current) =>
        current.filter((item) => item.workflowID !== workflow.workflowID),
      )
    } catch (error) {
      setDeleteError(error instanceof Error ? error.message : 'Could not delete workflow.')
    } finally {
      setDeletingWorkflowID(null)

      // after deleting, sync back to DB to remove dead elements
      useEffect(() => {
        const controller = new AbortController()
        setLoading(true)
        setLoadError(null)
        
        // call listWorkflows from saveWorkflow.ts, which syncs to DB
        void listWorkflows(controller.signal)
          .then(setWorkflows)
          .catch((error: unknown) => {
            if (!controller.signal.aborted) {
              setLoadError(error instanceof Error ? error.message : 'Could not load workflows.')
            }
          })
          .finally(() => {
            if (!controller.signal.aborted) setLoading(false)
          })

        return () => controller.abort()
      }, []
      )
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
      {loadError && <p role="alert">{loadError}</p>}
      {deleteError && <p role="alert">{deleteError}</p>}
      {loading && <p className="workflows-none">Loading workflows…</p>}

      {!loading && !loadError && !hasSaved && (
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
            <article className="wf-card" key={workflow.workflowID}>
              <div className="wf-preview">
                <WorkflowPreview workflowId={workflow.workflowID} name={workflow.name} />
              </div>
              <div className="wf-card-foot">
                <h2 title={workflow.name}>{workflow.name}</h2>
                <div className="wf-card-actions">
                  <button
                    type="button"
                    className="wf-edit"
                    onClick={() => navigate(`/workflows/${workflow.workflowID}`, { state: { name: workflow.name } })}
                    disabled={deletingWorkflowID !== null}
                    aria-label={`Edit ${workflow.name}`}
                  >
                    <img className="wf-action-icon wf-edit-icon" src={arrowRightIcon} alt=""/>
                  </button>
                  <button
                    type="button"
                    className="wf-delete"
                    onClick={() => handleDeleteWorkflow(workflow)}
                    disabled={deletingWorkflowID !== null}
                    aria-label={deletingWorkflowID === workflow.workflowID
                      ? `Deleting ${workflow.name}`
                      : `Delete ${workflow.name}`}
                  >
                    <img className="wf-action-icon" src={trashIcon} alt="" />
                  </button>
                </div>
              </div>
            </article>
          ))}
        </div>
        {!loading && !loadError && shown.length === 0 && (
          <p className="workflows-none">
            {q ? `No workflows match “${query}”.` : 'No workflows yet.'}
          </p>
        )}
      </section>
    </div>
  )
}
