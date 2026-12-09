import { useLayoutEffect, useMemo, useRef, useState } from 'react'
import { Outlet, useMatch } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import Sidebar from '../components/Sidebar/Sidebar'
import { WorkflowUnsavedContext } from '../features/workflows/WorkflowUnsavedContext'

export default function AppShell() {
  const inEditor = useMatch('/workflows/:workflowId') !== null
  const { logout } = useAuth()
  const [workflowUnsaved, setWorkflowUnsaved] = useState(false)
  const [logoutConfirmed, setLogoutConfirmed] = useState(false)
  const logoutDialog = useRef<HTMLDialogElement>(null)
  const unsavedContext = useMemo(() => ({
    setUnsaved: setWorkflowUnsaved,
    allowLogout: logoutConfirmed,
  }), [logoutConfirmed])

  useLayoutEffect(() => {
    if (!inEditor) setWorkflowUnsaved(false)
  }, [inEditor])

  const requestLogout = () => {
    if (workflowUnsaved) {
      logoutDialog.current?.showModal()
      return
    }
    logout()
  }

  const confirmLogout = () => {
    logoutDialog.current?.close()
    setLogoutConfirmed(true)
    logout()
  }

  return (
    <>
      <div className="shell">
        <Sidebar compact={inEditor} onLogout={requestLogout} />
        <WorkflowUnsavedContext.Provider value={unsavedContext}>
          <main className={inEditor ? 'main main--flush' : 'main'}>
            <Outlet />
          </main>
        </WorkflowUnsavedContext.Provider>
      </div>
      <dialog
        ref={logoutDialog}
        className="wf-leave-dialog"
        aria-labelledby="logout-warning-title"
        aria-describedby="logout-warning-message"
        onCancel={(event) => {
          event.preventDefault()
          logoutDialog.current?.close()
        }}
      >
        <h2 id="logout-warning-title">Log out and discard changes?</h2>
        <p id="logout-warning-message">This workflow has unsaved changes or an upload in progress. Logging out will leave the editor.</p>
        <div className="wf-leave-actions">
          <button type="button" className="wf-leave-stay" autoFocus onClick={() => logoutDialog.current?.close()}>
            Keep editing
          </button>
          <button type="button" className="wf-leave-discard" onClick={confirmLogout}>
            Log out
          </button>
        </div>
      </dialog>
    </>
  )
}
