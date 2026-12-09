import { api } from '../../../../api/client'
import type { ToolDef, ToolPort } from './types'

export interface CreateToolRequest {
  name: string
  imageReference: string
  description: string
  command: string
  inputs: ToolPort[]
  outputs: ToolPort[]
}

export function listTools(signal?: AbortSignal): Promise<ToolDef[]> {
  return api<ToolDef[]>('/api/tools', { signal })
}

export function createTool(request: CreateToolRequest): Promise<ToolDef> {
  return api<ToolDef>('/api/tools', {
    method: 'POST',
    body: JSON.stringify(request),
  })
}
