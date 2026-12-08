import { useState } from 'react'
import { fileMatchesFormats, formatList } from './formats'
import type { InputFlowNode, OutputFile } from './types'

interface Props {
  inputNodes: InputFlowNode[]
  files: Record<string, File>
  onFile: (nodeId: string, file: File | null) => void
  onReject: (msg: string) => void
  outputs: OutputFile[]
}

function download(o: OutputFile) {
  const url = URL.createObjectURL(new Blob([o.content], { type: 'text/plain' }))
  const a = document.createElement('a')
  a.href = url
  a.download = o.name
  a.click()
  URL.revokeObjectURL(url)
}

function InputSlot({ node, file, onFile, onReject }: {
  node: InputFlowNode
  file?: File
  onFile: Props['onFile']
  onReject: Props['onReject']
}) {
  const [over, setOver] = useState(false)
  const { formats, step, label } = node.data

  const accept = (f: File | undefined) => {
    if (!f) return
    if (!fileMatchesFormats(f.name, formats)) {
      onReject(`"${f.name}" can't go in ${step}: ${label}. Allowed formats: ${formatList(formats)}.`)
      return
    }
    onFile(node.id, f)
  }

  return (
    <div className="wf-slot">
      <div className="wf-slot-title">{step}: {label}</div>
      <div className="wf-slot-formats">Accepts {formatList(formats)}</div>
      {file ? (
        <div className="wf-slot-file">
          <span title={file.name}>{file.name}</span>
          <button className="wf-icon-btn" onClick={() => onFile(node.id, null)} aria-label="Remove file">✕</button>
        </div>
      ) : (
        <label
          className={`wf-drop${over ? ' over' : ''}`}
          onDragOver={(e) => { e.preventDefault(); setOver(true) }}
          onDragLeave={() => setOver(false)}
          onDrop={(e) => { e.preventDefault(); setOver(false); accept(e.dataTransfer.files[0]) }}
        >
          <input
            type="file" hidden
            accept={formats.length ? formats.map((f) => '.' + f).join(',') : undefined}
            onChange={(e) => { accept(e.target.files?.[0]); e.target.value = '' }}
          />
          <span>Drop a file here or click to browse</span>
        </label>
      )}
    </div>
  )
}

export default function FilesPanel({ inputNodes, files, onFile, onReject, outputs }: Props) {
  return (
    <div className="wf-files">
      <section className="wf-files-in">
        <h3>Input files</h3>
        {inputNodes.length === 0 ? (
          <p className="wf-empty">Drag an Input node onto the workspace. It will appear here so you can add its file.</p>
        ) : (
          inputNodes.map((n) => (
            <InputSlot key={n.id} node={n} file={files[n.id]} onFile={onFile} onReject={onReject} />
          ))
        )}
      </section>
      <section className="wf-files-out">
        <h3>Output files</h3>
        {outputs.length === 0 ? (
          <p className="wf-empty">Run the pipeline to get files for the outputs you checked.</p>
        ) : (
          <ul>
            {outputs.map((o) => (
              <li key={o.id}>
                <span title={o.path}>{o.name}</span>
                <button className="wf-link-btn" onClick={() => download(o)}>Download</button>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  )
}