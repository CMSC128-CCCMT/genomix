import { createContext } from 'react'
import type { ToolDef } from './types'

export interface EditorActions {
  tools: ToolDef[]
  openSettings: (nodeId: string) => void
  removeNode: (nodeId: string) => void
  toggleOutput: (nodeId: string, portId: string) => void
}

export const EditorActionsContext = createContext<EditorActions>({
  tools: [],
  openSettings: () => {},
  removeNode: () => {},
  toggleOutput: () => {},
})