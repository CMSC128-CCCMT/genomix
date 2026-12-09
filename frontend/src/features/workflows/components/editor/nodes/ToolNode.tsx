import { useContext } from 'react'
import { Handle, Position, type NodeProps } from '@xyflow/react'
import { EditorActionsContext } from '../EditorContext'
import { formatList } from '../formats'
import type { ToolFlowNode } from '../types'

export default function ToolNode({ id, data, selected }: NodeProps<ToolFlowNode>) {
  const { tools, removeNode, toggleOutput } = useContext(EditorActionsContext)
  const tool = tools.find((candidate) => candidate.toolID === data.toolId)

  return (
    <div className={`wf-node wf-node-tool${selected ? ' selected' : ''}`}>
      <div className="wf-node-head">
        <span className="wf-node-title">{data.step}: {tool?.name ?? 'Unknown tool'}</span>
        <button className="nodrag wf-icon-btn" onClick={() => removeNode(id)} title="Remove" aria-label="Remove node">✕</button>
      </div>
      {tool?.inputs.map((p) => (
        <div key={p.id} className="wf-port wf-port-in">
          <Handle type="target" position={Position.Left} id={p.id} />
          <div className="wf-port-text" title={`Accepts ${formatList(p.formats)}`}>
            <span className="wf-port-label">{p.label}</span>
            <span className="wf-port-fmt">Accepts: {formatList(p.formats)}</span>
          </div>
        </div>
      ))}
      {tool?.outputs.map((p) => (
        <div key={p.id} className="wf-port wf-port-out">
          <label className="nodrag wf-check">
            <input
              type="checkbox"
              checked={data.checkedOutputs.includes(p.id)}
              onChange={() => toggleOutput(id, p.id)}
            />
            <span className="wf-port-text">
              <span className="wf-port-label">{p.label}</span>
              <span className="wf-port-fmt">Format: {formatList(p.formats)}</span>
            </span>
          </label>
          <Handle type="source" position={Position.Right} id={p.id} />
        </div>
      ))}
    </div>
  )
}