import type { DragEvent } from 'react'
import {
  Background, BackgroundVariant, Controls, ReactFlow, useReactFlow,
  type Connection, type Edge, type OnEdgesChange, type OnNodesChange,
} from '@xyflow/react'
import InputDatasetNode from './nodes/InputDatasetNode'
import ToolNode from './nodes/ToolNode'
import InputSettingsPopup from './InputSettingsPopup'
import { DND_TYPE, type DragPayload, type FlowNode, type InputFlowNode, type InputNodeData } from './types'

const nodeTypes = { inputDataset: InputDatasetNode, tool: ToolNode }

interface Props {
  nodes: FlowNode[]
  edges: Edge[]
  onNodesChange: OnNodesChange<FlowNode>
  onEdgesChange: OnEdgesChange
  onConnect: (c: Connection) => void
  onAddNode: (p: DragPayload, pos: { x: number; y: number }) => void
  settingsNode: InputFlowNode | null
  onUpdateInput: (id: string, patch: Partial<InputNodeData>) => void
  onCloseSettings: () => void
  toast: { msg: string; kind: 'error' | 'info' } | null
}

export default function EditorCanvas(p: Props) {
  const { screenToFlowPosition } = useReactFlow()

  const onDragOver = (e: DragEvent) => {
    e.preventDefault()
    e.dataTransfer.dropEffect = 'move'
  }
  const onDrop = (e: DragEvent) => {
    e.preventDefault()
    const raw = e.dataTransfer.getData(DND_TYPE)
    if (!raw) return
    p.onAddNode(JSON.parse(raw) as DragPayload, screenToFlowPosition({ x: e.clientX, y: e.clientY }))
  }

  return (
    <div className="wf-canvas">
      <ReactFlow
        nodes={p.nodes}
        edges={p.edges}
        nodeTypes={nodeTypes}
        onNodesChange={p.onNodesChange}
        onEdgesChange={p.onEdgesChange}
        onConnect={p.onConnect}
        onDrop={onDrop}
        onDragOver={onDragOver}
        deleteKeyCode={['Backspace', 'Delete']}
        defaultEdgeOptions={{ interactionWidth: 24 }}
        onEdgeDoubleClick={(_, edge) => p.onEdgesChange([{ id: edge.id, type: 'remove' }])}
        minZoom={0.3}
        fitView
      >
        <Background variant={BackgroundVariant.Dots} gap={24} size={3} color="#cfd6df" />
        <Controls showInteractive={false} />
      </ReactFlow>

      {p.settingsNode && (
        <InputSettingsPopup
          key={p.settingsNode.id}
          node={p.settingsNode}
          onChange={(patch) => p.onUpdateInput(p.settingsNode!.id, patch)}
          onClose={p.onCloseSettings}
        />
      )}

      {p.toast && <div className={`wf-toast ${p.toast.kind}`} role="alert">{p.toast.msg}</div>}
    </div>
  )
}