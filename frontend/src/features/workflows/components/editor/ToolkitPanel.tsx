import { useMemo, useState, type DragEvent, type FormEvent } from 'react'
import { createTool, installTool } from './toolApi'
import { DND_TYPE, type DragPayload, type ToolDef, type ToolPort } from './types'

interface Props {
  tools: ToolDef[]
  onToolCreated: (tool: ToolDef) => void
  onToolUpdated: (tool: ToolDef) => void
}

interface PortDraft {
  id: string
  label: string
  formats: string
}

function startDrag(e: DragEvent, payload: DragPayload) {
  e.dataTransfer.setData(DND_TYPE, JSON.stringify(payload))
  e.dataTransfer.effectAllowed = 'move'
}

function makePortId(label: string, usedIds: Set<string>): string {
  const base = label.toLowerCase().replace(/[^a-z0-9]+/g, '_').replace(/^_+|_+$/g, '').slice(0, 100) || 'port'
  let candidate = base
  let suffix = 2
  while (usedIds.has(candidate)) {
    const suffixText = `_${suffix++}`
    candidate = `${base.slice(0, 100 - suffixText.length)}${suffixText}`
  }
  usedIds.add(candidate)
  return candidate
}

function toPorts(ports: PortDraft[]): ToolPort[] {
  const usedIds = new Set(ports.map((port) => port.id).filter(Boolean))
  return ports.map((port) => {
    const id = port.id || makePortId(port.label, usedIds)
    usedIds.add(id)
    return {
      id,
      label: port.label.trim(),
      formats: port.formats.split(',').map((format) => format.trim()).filter(Boolean),
    }
  })
}

function PortFields({
  title,
  ports,
  onChange,
}: {
  title: string
  ports: PortDraft[]
  onChange: (ports: PortDraft[]) => void
}) {
  const update = (index: number, patch: Partial<PortDraft>) =>
    onChange(ports.map((port, i) => {
      if (i !== index) return port
      const id = port.id || (patch.label ? makePortId(patch.label, new Set(
        ports.filter((_, portIndex) => portIndex !== index).map((other) => other.id).filter(Boolean),
      )) : '')
      return { ...port, ...patch, id }
    }))

  return (
    <fieldset className="wf-tool-port-fields">
      <legend>{title} ports</legend>
      {ports.map((port, index) => (
        <div className="wf-tool-port-row" key={`${title}-${index}`}>
          <input
            aria-label={`${title} port label`}
            placeholder="Label"
            value={port.label}
            onChange={(event) => update(index, { label: event.target.value })}
            required
          />
          <small className="wf-tool-port-key">
            {port.id
              ? <>Key: <code>{port.id}</code></>
              : port.label
                ? <>Key: <code>{makePortId(port.label, new Set(
                  ports.filter((_, portIndex) => portIndex !== index).map((other) => other.id).filter(Boolean),
                ))}</code></>
                : 'Enter a label to generate the key.'}
          </small>
          <input
            aria-label={`${title} port formats`}
            placeholder="fastq, fastq.gz (blank = any)"
            value={port.formats}
            onChange={(event) => update(index, { formats: event.target.value })}
          />
          <button type="button" className="wf-icon-btn" onClick={() => onChange(ports.filter((_, i) => i !== index))} aria-label={`Remove ${title} port`}>
            ×
          </button>
        </div>
      ))}
      <button
        type="button"
        className="wf-link-btn"
        onClick={() => onChange([...ports, { id: '', label: '', formats: '' }])}
      >
        + Add {title.toLowerCase()} port
      </button>
    </fieldset>
  )
}

function ToolCreationForm({ onToolCreated }: Pick<Props, 'onToolCreated'>) {
  const [inputs, setInputs] = useState<PortDraft[]>([])
  const [outputs, setOutputs] = useState<PortDraft[]>([])
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setError('')
    setSubmitting(true)
    const formElement = event.currentTarget
    const form = new FormData(formElement)

    try {
      const tool = await createTool({
        name: String(form.get('name') ?? ''),
        imageReference: String(form.get('imageReference') ?? ''),
        description: String(form.get('description') ?? ''),
        command: String(form.get('command') ?? ''),
        inputs: toPorts(inputs),
        outputs: toPorts(outputs),
      })
      onToolCreated(tool)
      formElement.reset()
      setInputs([])
      setOutputs([])
    } catch (submitError) {
      setError(submitError instanceof Error ? submitError.message : 'Could not create tool.')
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <details className="wf-tool-create">
      <summary>Add tool</summary>
      <form onSubmit={submit}>
        <label>Name<input name="name" required maxLength={200} /></label>
        <label>Docker image<input name="imageReference" placeholder="image:tag" required maxLength={500} /></label>
        <label>Description<input name="description" /></label>
        <PortFields title="Input" ports={inputs} onChange={setInputs} />
        <PortFields title="Output" ports={outputs} onChange={setOutputs} />
        <label>
          Command
          <textarea name="command" required rows={3} />
        </label>
        <p className="wf-hint">Use the generated keys shown above inside [[key]]. Write outputs to /out as key.extension.</p>
        {error && <p className="wf-field-error" role="alert">{error}</p>}
        <button type="submit" disabled={submitting}>{submitting ? 'Submitting…' : 'Register tool'}</button>
      </form>
    </details>
  )
}

const statusLabel = (status: ToolDef['status']) => ({
  NOT_INSTALLED: 'Not installed',
  INSTALLING: 'Installing',
  INSTALLED: 'Ready',
  FAILED: 'Install failed',
})[status]

export default function ToolkitPanel({ tools, onToolCreated, onToolUpdated }: Props) {
  const [query, setQuery] = useState('')
  const [closed, setClosed] = useState<Record<string, boolean>>({})
  const [installingIds, setInstallingIds] = useState<Set<string>>(() => new Set())
  const [installError, setInstallError] = useState('')
  const q = query.trim().toLowerCase()

  const groups = useMemo(() => {
    const map = new Map<string, ToolDef[]>()
    tools
      .filter((tool) =>
        !q ||
        tool.name.toLowerCase().includes(q) ||
        (tool.category ?? 'Tools').toLowerCase().includes(q) ||
        tool.description.toLowerCase().includes(q))
      .forEach((tool) => {
        const category = tool.category ?? 'Tools'
        map.set(category, [...(map.get(category) ?? []), tool])
      })
    return [...map.entries()]
  }, [q, tools])

  const showInput = !q || 'input'.includes(q)
  const isOpen = (category: string) => Boolean(q) || !closed[category]
  const toggle = (category: string) => setClosed((current) => ({ ...current, [category]: !current[category] }))
  const requestInstall = async (toolId: string) => {
    setInstallError('')
    setInstallingIds((current) => new Set(current).add(toolId))
    try {
      onToolUpdated(await installTool(toolId))
    } catch (error) {
      setInstallError(error instanceof Error ? error.message : 'Could not install tool.')
    } finally {
      setInstallingIds((current) => {
        const next = new Set(current)
        next.delete(toolId)
        return next
      })
    }
  }

  return (
    <div className="wf-toolkit">
      <h2>Tools</h2>
      <ToolCreationForm onToolCreated={onToolCreated} />
      <input
        className="wf-search"
        placeholder={`Search ${tools.length} tools...`}
        value={query}
        onChange={(event) => setQuery(event.target.value)}
      />
      {installError && <p className="wf-field-error" role="alert">{installError}</p>}
      <div className="wf-toolkit-list">
        {showInput && (
          <section className="wf-cat">
            <button className="wf-cat-head" onClick={() => toggle('Input')}>
              <span>{isOpen('Input') ? '▾' : '▸'} Input</span><span>1</span>
            </button>
            {isOpen('Input') && (
              <div
                className="wf-tool-item" draggable
                onDragStart={(event) => startDrag(event, { kind: 'input' })}
                title="Supplies a dataset to tools"
              >
                <span>Input</span><small>any type</small>
              </div>
            )}
          </section>
        )}
        {groups.map(([category, categoryTools]) => (
          <section key={category} className="wf-cat">
            <button className="wf-cat-head" onClick={() => toggle(category)}>
              <span>{isOpen(category) ? '▾' : '▸'} {category}</span><span>{categoryTools.length}</span>
            </button>
            {isOpen(category) && categoryTools.map((tool) => {
              const ready = tool.status === 'INSTALLED'
              const isInstalling = tool.status === 'INSTALLING' || installingIds.has(tool.toolID)
              return (
                <div key={tool.toolID} className="wf-tool-row">
                  <div
                    className={`wf-tool-item${ready ? '' : ' unavailable'}`}
                    draggable={ready}
                    onDragStart={(event) => ready && startDrag(event, { kind: 'tool', toolId: tool.toolID })}
                    title={ready ? tool.description : `${tool.description} (${statusLabel(tool.status)})`}
                    aria-disabled={!ready}
                  >
                    <span>{tool.name}</span><small>{isInstalling && tool.status !== 'INSTALLING' ? 'Submitting…' : statusLabel(tool.status)}</small>
                  </div>
                  {!ready && tool.status !== 'INSTALLING' && (
                    <button
                      type="button"
                      className="wf-tool-install-btn"
                      disabled={isInstalling}
                      onClick={() => void requestInstall(tool.toolID)}
                      aria-label={`${tool.status === 'FAILED' ? 'Retry' : 'Install'} ${tool.name}`}
                    >
                      {isInstalling ? '…' : tool.status === 'FAILED' ? 'Retry' : 'Install'}
                    </button>
                  )}
                </div>
              )
            })}
          </section>
        ))}
        {!showInput && groups.length === 0 && <p className="wf-empty">No tools match "{query}".</p>}
        {showInput && groups.length === 0 && tools.length === 0 && <p className="wf-empty">No registered tools yet.</p>}
      </div>
    </div>
  )
}
