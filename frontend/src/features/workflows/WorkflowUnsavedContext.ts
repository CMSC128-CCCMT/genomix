import { createContext } from 'react'

export interface WorkflowUnsavedState {
  setUnsaved: (unsaved: boolean) => void
  allowLogout: boolean
}

export const WorkflowUnsavedContext = createContext<WorkflowUnsavedState>({
  setUnsaved: () => {},
  allowLogout: false,
})
