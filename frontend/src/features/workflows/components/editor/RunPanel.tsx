interface Props {
  runDir: string
  onRunDir: (v: string) => void
  onRun: () => void
  running?: boolean
}

export default function RunPanel({ runDir, onRunDir, onRun, running = false }: Props) {
  return (
    <div className="wf-run">
      <label htmlFor="wf-run-dir">Run directory name</label>
      <input id="wf-run-dir" value={runDir} onChange={(e) => onRunDir(e.target.value)} />
      <button className="wf-run-btn" onClick={onRun} disabled={running}>
        {running ? 'Running…' : '▷ Run Pipeline'}
      </button>
    </div>
  )
}
