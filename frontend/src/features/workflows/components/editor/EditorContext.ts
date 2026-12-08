import { createContext } from 'react'

export interface EditorActions {
  openSettings: (nodeId: string) => void
  removeNode: (nodeId: string) => void
  toggleOutput: (nodeId: string, portId: string) => void
}

export const EditorActionsContext = createContext<EditorActions>({
  openSettings: () => {},
  removeNode: () => {},
  toggleOutput: () => {},
})