import type { Edge } from '@xyflow/react'
import type { FlowNode } from './types'

// Mock persistence (no backend yet): workflows are saved as JSON in localStorage.
export interface SavedWorkflow {
  name: string
  nodes: FlowNode[]
  edges: Edge[]
}

const key = (id: string) => `genomix.mock.workflow.${id}`

/** React Flow state -> saved JSON. Strips UI-only fields (selected, measured size...). */
export function serialize(name: string, nodes: FlowNode[], edges: Edge[]): SavedWorkflow {
  return {
    name,
    nodes: nodes.map((n) => ({
      id: n.id,
      type: n.type,
      position: { x: Math.round(n.position.x), y: Math.round(n.position.y) },
      data: n.data,
    })) as FlowNode[],
    edges: edges.map((e) => ({
      id: e.id,
      source: e.source,
      sourceHandle: e.sourceHandle,
      target: e.target,
      targetHandle: e.targetHandle,
    })),
  }
}

export function loadWorkflow(id: string): SavedWorkflow | null {
  try {
    const raw = localStorage.getItem(key(id))
    return raw ? (JSON.parse(raw) as SavedWorkflow) : null
  } catch {
    return null
  }
}

export function saveWorkflow(id: string, wf: SavedWorkflow) {
  try {
    localStorage.setItem(key(id), JSON.stringify(wf))
  } catch {
    /* storage unavailable: ignore in mock mode */
  }
}

export function removeWorkflow(id: string) {
  try {
    localStorage.removeItem(key(id))
    localStorage.removeItem(`genomix.mock.inputs.${id}`)
  } catch {
    /* storage unavailable: ignore local cache cleanup */
  }
}