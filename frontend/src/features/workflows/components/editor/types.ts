import type { Node } from '@xyflow/react'

/** formats: empty array means "any format". */
export interface ToolPort {
  id: string
  label: string
  formats: string[]
}

export interface ToolDef {
  toolID: string
  name: string
  description: string
  imageReference: string
  status: 'NOT_INSTALLED' | 'INSTALLING' | 'INSTALLED' | 'FAILED'
  category?: string
  version?: string
  inputs: ToolPort[]
  outputs: ToolPort[]
}

export type InputNodeData = {
  step: number
  label: string
  formats: string[] // empty = accepts anything
  annotation: string
  fileID?: string
}
export type ToolNodeData = {
  step: number
  toolId: string
  checkedOutputs: string[] // output port ids the user ticked
}

export type InputFlowNode = Node<InputNodeData, 'inputDataset'>
export type ToolFlowNode = Node<ToolNodeData, 'tool'>
export type FlowNode = InputFlowNode | ToolFlowNode

export const isInput = (n: FlowNode): n is InputFlowNode => n.type === 'inputDataset'
export const isTool = (n: FlowNode): n is ToolFlowNode => n.type === 'tool'

export type DragPayload = { kind: 'input' } | { kind: 'tool'; toolId: string }
export const DND_TYPE = 'application/x-genomix-node'

export interface OutputFile {
  id: string
  name: string
  path: string
  downloadUrl: string
}
