interface Props {
  runDir: string
  onRunDir: (v: string) => void
  onRun: () => void
}

export default function RunPanel({ runDir, onRunDir, onRun }: Props) {
  return (
    <div className="wf-run">
      <label htmlFor="wf-run-dir">Run directory name</label>
      <input id="wf-run-dir" value={runDir} onChange={(e) => onRunDir(e.target.value)} />
      <button className="wf-run-btn" onClick={onRun}>▷ Run Pipeline</button>
    </div>
  )
}