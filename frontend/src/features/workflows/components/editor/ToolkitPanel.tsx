import { useMemo, useState, type DragEvent } from 'react'
import { DUMMY_TOOLS } from './dummyTools'
import { DND_TYPE, type DragPayload, type ToolDef } from './types'

function startDrag(e: DragEvent, payload: DragPayload) {
  e.dataTransfer.setData(DND_TYPE, JSON.stringify(payload))
  e.dataTransfer.effectAllowed = 'move'
}

export default function ToolkitPanel() {
  const [query, setQuery] = useState('')
  const [closed, setClosed] = useState<Record<string, boolean>>({})
  const q = query.trim().toLowerCase()

  const groups = useMemo(() => {
    const map = new Map<string, ToolDef[]>()
    DUMMY_TOOLS.filter((t) => !q || t.name.toLowerCase().includes(q) || t.category.toLowerCase().includes(q))
      .forEach((t) => map.set(t.category, [...(map.get(t.category) ?? []), t]))
    return [...map.entries()]
  }, [q])

  const showInput = !q || 'input'.includes(q)
  const isOpen = (cat: string) => Boolean(q) || !closed[cat]
  const toggle = (cat: string) => setClosed((c) => ({ ...c, [cat]: !c[cat] }))

  return (
    <div className="wf-toolkit">
      <h2>Tools</h2>
      <input
        className="wf-search"
        placeholder={`Search ${DUMMY_TOOLS.length} tools...`}
        value={query}
        onChange={(e) => setQuery(e.target.value)}
      />
      <div className="wf-toolkit-list">
        {showInput && (
          <section className="wf-cat">
            <button className="wf-cat-head" onClick={() => toggle('Input')}>
              <span>{isOpen('Input') ? '▾' : '▸'} Input</span><span>1</span>
            </button>
            {isOpen('Input') && (
              <div
                className="wf-tool-item" draggable
                onDragStart={(e) => startDrag(e, { kind: 'input' })}
                title="Supplies a dataset to tools"
              >
                <span>Input</span><small>any type</small>
              </div>
            )}
          </section>
        )}
        {groups.map(([cat, tools]) => (
          <section key={cat} className="wf-cat">
            <button className="wf-cat-head" onClick={() => toggle(cat)}>
              <span>{isOpen(cat) ? '▾' : '▸'} {cat}</span><span>{tools.length}</span>
            </button>
            {isOpen(cat) && tools.map((t) => (
              <div
                key={t.toolID} className="wf-tool-item" draggable
                onDragStart={(e) => startDrag(e, { kind: 'tool', toolId: t.toolID })}
                title={t.description}
              >
                <span>{t.name}</span><small>v{t.version}</small>
              </div>
            ))}
          </section>
        ))}
        {!showInput && groups.length === 0 && <p className="wf-empty">No tools match "{query}".</p>}
      </div>
    </div>
  )
}