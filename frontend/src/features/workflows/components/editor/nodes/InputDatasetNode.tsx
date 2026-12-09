import { useContext } from 'react'
import { Handle, Position, type NodeProps } from '@xyflow/react'
import { EditorActionsContext } from '../EditorContext'
import { formatList } from '../formats'
import type { InputFlowNode } from '../types'

export default function InputDatasetNode({ id, data, selected }: NodeProps<InputFlowNode>) {
  const { openSettings, removeNode } = useContext(EditorActionsContext)
  return (
    <div className={`wf-node wf-node-input${selected ? ' selected' : ''}`}>
      <div className="wf-node-head">
        <span className="wf-node-title">{data.step}: {data.label}</span>
        <button className="nodrag wf-icon-btn" onClick={() => openSettings(id)} title="Settings" aria-label="Open settings">⚙</button>
        <button className="nodrag wf-icon-btn" onClick={() => removeNode(id)} title="Remove" aria-label="Remove node">✕</button>
      </div>
      <div className="wf-port wf-port-out">
        <div className="wf-port-text">
          <span className="wf-port-label">Output</span>
          <span className="wf-port-fmt">Format: {formatList(data.formats)}</span>
        </div>
        <Handle type="source" position={Position.Right} id="output" />
      </div>
    </div>
  )
}