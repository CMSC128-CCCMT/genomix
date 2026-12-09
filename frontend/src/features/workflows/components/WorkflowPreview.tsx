import { getTool } from './editor/dummyTools'
import { loadWorkflow } from './editor/mockStore'
import type { FlowNode } from './editor/types'

// Approximate editor node sizes keep the saved canvas layout proportional in the preview.
const NODE_W = 210
const nodeH = (node: FlowNode) => {
  if (node.type === 'inputDataset') return 78
  const tool = getTool(node.data.toolId)
  return 34 + 44 * ((tool?.inputs.length ?? 0) + (tool?.outputs.length ?? 0) || 1)
}

/** Read-only miniature of a workflow's last saved version. */
export default function WorkflowPreview({ workflowId, name }: { workflowId: string; name: string }) {
  const workflow = loadWorkflow(workflowId)

  if (!workflow || workflow.nodes.length === 0)
    return <div className="wf-preview-empty">No steps yet</div>

  const nodesById = new Map(workflow.nodes.map((node) => [node.id, node]))
  const xs = workflow.nodes.flatMap((node) => [node.position.x, node.position.x + NODE_W])
  const ys = workflow.nodes.flatMap((node) => [node.position.y, node.position.y + nodeH(node)])
  const pad = 40
  let minX = Math.min(...xs) - pad
  let maxX = Math.max(...xs) + pad
  let minY = Math.min(...ys) - pad
  let maxY = Math.max(...ys) + pad
  const minW = 600
  const minH = 320

  if (maxX - minX < minW) {
    const center = (minX + maxX) / 2
    minX = center - minW / 2
    maxX = center + minW / 2
  }
  if (maxY - minY < minH) {
    const center = (minY + maxY) / 2
    minY = center - minH / 2
    maxY = center + minH / 2
  }

  return (
    <svg
      viewBox={`${minX} ${minY} ${maxX - minX} ${maxY - minY}`}
      preserveAspectRatio="xMidYMid meet"
      role="img"
      aria-label={`Preview of ${name}: ${workflow.nodes.length} steps`}
    >
      {workflow.edges.map((edge) => {
        const source = nodesById.get(edge.source)
        const target = nodesById.get(edge.target)
        if (!source || !target) return null

        const x1 = source.position.x + NODE_W
        const y1 = source.position.y + nodeH(source) / 2
        const x2 = target.position.x
        const y2 = target.position.y + nodeH(target) / 2
        const dx = Math.max(40, Math.abs(x2 - x1) / 2)
        return (
          <path
            key={edge.id}
            d={`M${x1},${y1} C${x1 + dx},${y1} ${x2 - dx},${y2} ${x2},${y2}`}
            fill="none"
            stroke="#8a97a6"
            strokeWidth={1.5}
            vectorEffect="non-scaling-stroke"
          />
        )
      })}
      {workflow.nodes.map((node) => {
        const isInput = node.type === 'inputDataset'
        const height = nodeH(node)
        return (
          <g key={node.id}>
            <rect
              x={node.position.x}
              y={node.position.y}
              width={NODE_W}
              height={height}
              rx={8}
              fill="#fff"
              stroke={isInput ? '#9dbfdf' : '#a9cdb4'}
              strokeWidth={1.5}
              vectorEffect="non-scaling-stroke"
            />
            <path
              d={`M${node.position.x},${node.position.y + 34} V${node.position.y + 8} a8,8 0 0 1 8,-8 H${node.position.x + NODE_W - 8} a8,8 0 0 1 8,8 V${node.position.y + 34} Z`}
              fill={isInput ? '#d8e7f5' : '#d9eddf'}
            />
          </g>
        )
      })}
    </svg>
  )
}
