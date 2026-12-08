import { useMemo, useState } from 'react'
import { PRESET_FORMATS, describeFormat, formatList, normalizeFormat, sortFormats } from './formats'
import type { InputFlowNode, InputNodeData } from './types'

interface Props {
  node: InputFlowNode
  onChange: (patch: Partial<InputNodeData>) => void
  onClose: () => void
}

export default function InputSettingsPopup({ node, onChange, onClose }: Props) {
  const { step, label, formats, annotation } = node.data
  const [custom, setCustom] = useState('')
  const [err, setErr] = useState('')
  const [hover, setHover] = useState<string | null>(null)

  const options = useMemo(() => sortFormats([...new Set([...PRESET_FORMATS, ...formats])]), [formats])

  const toggle = (f: string) =>
    onChange({ formats: formats.includes(f) ? formats.filter((x) => x !== f) : sortFormats([...formats, f]) })

  const addCustom = () => {
    const f = normalizeFormat(custom)
    if (!f) { setErr('Use letters and numbers only, like fa or fasta.gz.'); return }
    if (!formats.includes(f)) onChange({ formats: sortFormats([...formats, f]) })
    setCustom('')
    setErr('')
  }

  return (
    <aside className="wf-popup" aria-label="Input dataset settings">
      <div className="wf-popup-head">
        <strong>{step}: {label}</strong>
        <button className="wf-icon-btn" onClick={onClose} aria-label="Close settings">✕</button>
      </div>

      <label className="wf-field">Label
        <input value={label} onChange={(e) => onChange({ label: e.target.value })} />
      </label>

      <div className="wf-field">
        <span>Formats <em>(optional)</em></span>
        <p className="wf-hint">Accepts: {formatList(formats)}</p>
        <ul className="wf-format-list">
          {options.map((f) => (
            <li key={f}>
              <button
                className={formats.includes(f) ? 'on' : ''}
                onClick={() => toggle(f)}
                onMouseEnter={() => setHover(f)}
                onMouseLeave={() => setHover(null)}
                title={describeFormat(f)}
              >
                <span>{formats.includes(f) ? '✓' : ''}</span>{f}
              </button>
            </li>
          ))}
        </ul>
        <p className="wf-format-desc">{hover ? describeFormat(hover) : 'Hover a format to see what it is.'}</p>
        {formats.length > 0 && (
          <button className="wf-link-btn" onClick={() => onChange({ formats: [] })}>Accept any format</button>
        )}
        <div className="wf-custom">
          <input
            placeholder="Add custom extension"
            value={custom}
            onChange={(e) => { setCustom(e.target.value); setErr('') }}
            onKeyDown={(e) => e.key === 'Enter' && addCustom()}
          />
          <button onClick={addCustom}>+ Add</button>
        </div>
        {err && <p className="wf-field-error">{err}</p>}
      </div>

      <label className="wf-field">Step annotation
        <textarea rows={3} value={annotation} onChange={(e) => onChange({ annotation: e.target.value })} />
      </label>
    </aside>
  )
}