import { useState } from 'react'
import { fileMatchesFormats, formatList } from './formats'
import type { InputUpload } from './useInputUploads'
import type { InputFlowNode, OutputFile } from './types'

interface Props {
  inputNodes: InputFlowNode[]
  uploads: Record<string, InputUpload>
  onFile: (nodeId: string, file: File | null) => void
  onRetry: (nodeId: string) => void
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

function InputSlot({ node, upload, onFile, onRetry, onReject }: {
  node: InputFlowNode
  upload?: InputUpload
  onFile: Props['onFile']
  onRetry: Props['onRetry']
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
      {upload ? (
        <>
          <div className="wf-slot-file">
            <span title={upload.fileName}>{upload.fileName}</span>
            <button
              className="wf-icon-btn" onClick={() => onFile(node.id, null)}
              aria-label={upload.status === 'uploading' ? 'Cancel upload' : 'Remove file'}
            >✕</button>
          </div>
          {upload.status === 'uploading' && (
            <div className="wf-slot-status">
              <progress value={upload.progress} max={1} aria-label={`Uploading ${upload.fileName}`} />
              <span>{upload.progress < 1 ? `Uploading ${Math.floor(upload.progress * 100)}%` : 'Finishing…'}</span>
            </div>
          )}
          {upload.status === 'done' && <div className="wf-slot-status">Uploaded</div>}
          {upload.status === 'error' && (
            <div className="wf-slot-status error" role="alert">
              <span>{upload.error}</span>
              <button className="wf-link-btn" onClick={() => onRetry(node.id)}>Retry</button>
            </div>
          )}
        </>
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

export default function FilesPanel({ inputNodes, uploads, onFile, onRetry, onReject, outputs }: Props) {
  return (
    <div className="wf-files">
      <section className="wf-files-in">
        <h3>Input files</h3>
        {inputNodes.length === 0 ? (
          <p className="wf-empty">Drag an Input node onto the workspace. It will appear here so you can add its file.</p>
        ) : (
          inputNodes.map((n) => (
            <InputSlot
              key={n.id} node={n} upload={uploads[n.id]}
              onFile={onFile} onRetry={onRetry} onReject={onReject}
            />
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