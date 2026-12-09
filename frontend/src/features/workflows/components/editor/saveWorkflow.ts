import type { Edge } from '@xyflow/react'
import { ApiError, api } from '../../../../api/client'
import type { SavedWorkflow } from './mockStore'
import { isInput, isTool, type FlowNode } from './types'

export interface SaveWorkflowRequest {
  workflowID: string
  name: string
  nodeDefinitions: WorkflowNodeDefinition[]
  edgeDefinitions: WorkflowEdgeDefinition[]
}

interface WorkflowNodeDefinition {
  clientID: string
  type: 'TOOL' | 'INPUT'
  toolID: string | null
  fileID: string | null
  x: number
  y: number
  commandOverride: string | null
}

interface WorkflowEdgeDefinition {
  sourceClientID: string
  destinationClientID: string
  sourceOutputName: string
  destinationInputName: string
}

interface WorkflowResponse {
  workflowID: string
  name: string
  nodes: WorkflowNodeResponse[]
  edges: WorkflowEdgeResponse[]
}

interface WorkflowNodeResponse {
  workflowNodeID: string
  type: 'TOOL' | 'INPUT'
  toolID: string | null
  fileID: string | null
  posX: number
  posY: number
  commandOverride: string | null
}

interface WorkflowEdgeResponse {
  workflowEdgeID: string
  sourceNodeID: string
  destinationNodeID: string
  sourceOutputName: string
  destinationInputName: string
}

export interface CreateWorkflowResponse {
  newID: string
  name: string
}

export interface WorkflowListItem {
  workflowID: string
  name: string
  createdAt: string
  modifiedAt: string
}

export interface SaveWorkflowResponse {
  workflowID: string
  nodes: Array<{
    clientID: string
    workflowNodeID: string
  }>
}

export async function createWorkflow(name: string): Promise<CreateWorkflowResponse> {
  return api<CreateWorkflowResponse>('/api/workflows', {
    method: 'POST',
    body: JSON.stringify({ name }),
  })
}

export async function listWorkflows(signal?: AbortSignal): Promise<WorkflowListItem[]> {
  return api<WorkflowListItem[]>('/api/workflows', { signal })
}

export async function deleteWorkflow(workflowID: string): Promise<void> {
  await api<unknown>(`/api/workflows/${encodeURIComponent(workflowID)}`, {
    method: 'DELETE',
  })
}

export async function loadWorkflow(
  workflowID: string,
  signal?: AbortSignal,
): Promise<SavedWorkflow | null> {
  if (!isGuid(workflowID)) return null

  try {
    const workflow = await api<WorkflowResponse>(
      `/api/workflows/${encodeURIComponent(workflowID)}`,
      { signal },
    )
    return deserialize(workflow)
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) return null
    throw error
  }
}

function deserialize(workflow: WorkflowResponse): SavedWorkflow {
  const edges: Edge[] = workflow.edges.map((edge) => ({
    id: edge.workflowEdgeID,
    source: edge.sourceNodeID,
    sourceHandle: edge.sourceOutputName,
    target: edge.destinationNodeID,
    targetHandle: edge.destinationInputName,
  }))

  const nodes: FlowNode[] = workflow.nodes.map((node, index) => {
    const step = index + 1
    const position = { x: node.posX, y: node.posY }

    if (node.type === 'INPUT') {
      return {
        id: node.workflowNodeID,
        type: 'inputDataset',
        position,
        data: {
          step,
          label: 'Input Dataset',
          formats: [],
          annotation: '',
          fileID: node.fileID ?? undefined,
        },
      }
    }

    if (!node.toolID) {
      throw new Error(`Workflow tool node ${node.workflowNodeID} has no tool ID.`)
    }

    return {
      id: node.workflowNodeID,
      type: 'tool',
      position,
      data: {
        step,
        toolId: node.toolID,
        checkedOutputs: edges
          .filter((edge) => edge.source === node.workflowNodeID && edge.sourceHandle)
          .map((edge) => edge.sourceHandle!),
        commandOverride: node.commandOverride,
      },
    }
  })

  return { name: workflow.name, nodes, edges }
}

export function serialize(
  workflowID: string,
  name: string,
  nodes: FlowNode[],
  edges: Edge[],
  fileIDsByNodeID: Readonly<Record<string, string | undefined>>,
): SaveWorkflowRequest {
  if (!isGuid(workflowID)) {
    throw new Error('This is a local sample workflow. Create a new workflow before saving to the server.')
  }

  const nodeDefinitions = nodes.map((node): WorkflowNodeDefinition => {
    if (isTool(node) && !isGuid(node.data.toolId)) {
      throw new Error(
        `Tool ID "${node.data.toolId}" is not a backend tool GUID. Use a tool registered by the API.`,
      )
    }

    return {
      clientID: node.id,
      type: isInput(node) ? 'INPUT' : 'TOOL',
      toolID: isTool(node) ? node.data.toolId : null,
      fileID: isInput(node) ? fileIDsByNodeID[node.id] ?? node.data.fileID ?? null : null,
      x: Math.round(node.position.x),
      y: Math.round(node.position.y),
      commandOverride: isTool(node) ? node.data.commandOverride ?? null : null,
    }
  })

  const edgeDefinitions = edges.map((edge): WorkflowEdgeDefinition => {
    if (!edge.sourceHandle || !edge.targetHandle) {
      throw new Error('Every workflow connection must have source and destination ports.')
    }

    return {
      sourceClientID: edge.source,
      destinationClientID: edge.target,
      sourceOutputName: edge.sourceHandle,
      destinationInputName: edge.targetHandle,
    }
  })

  return { workflowID, name, nodeDefinitions, edgeDefinitions }
}

export async function saveWorkflow(
  workflowID: string,
  name: string,
  nodes: FlowNode[],
  edges: Edge[],
  fileIDsByNodeID: Readonly<Record<string, string | undefined>>,
): Promise<SaveWorkflowResponse> {
  const request = serialize(workflowID, name, nodes, edges, fileIDsByNodeID)
  return api<SaveWorkflowResponse>('/api/workflows/save', {
    method: 'POST',
    body: JSON.stringify(request),
  })
}

function isGuid(value: string): boolean {
  return /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value)
}
