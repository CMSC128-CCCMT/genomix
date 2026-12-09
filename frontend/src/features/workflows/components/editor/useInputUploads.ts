import { useCallback, useEffect, useRef, useState } from 'react'
import { api, ApiError } from '../../../../api/client'
import { uploadFile } from '../../../../api/uploads'

export interface InputUpload {
  fileName: string
  status: 'uploading' | 'done' | 'error'
  progress: number // 0 to 1
  fileID?: string // set once the server has the file
  file?: File // kept for Retry
  error?: string
}

// Finished uploads are remembered per workflow so they survive a refresh.
type Saved = Record<string, { fileID: string; fileName: string }> // key = node id

const storageKey = (workflowId: string) => `genomix.mock.inputs.${workflowId}`

function loadSaved(workflowId: string): Saved {
  try {
    return JSON.parse(localStorage.getItem(storageKey(workflowId)) ?? '{}') as Saved
  } catch {
    return {}
  }
}

function setSaved(workflowId: string, nodeId: string, value: Saved[string] | null) {
  const all = loadSaved(workflowId)
  if (value) all[nodeId] = value
  else delete all[nodeId]
  try {
    localStorage.setItem(storageKey(workflowId), JSON.stringify(all))
  } catch {
    /* storage unavailable: ignore */
  }
}

export function useInputUploads(workflowId: string, uploaderId: string) {
  const [uploads, setUploads] = useState<Record<string, InputUpload>>(() =>
    Object.fromEntries(
      Object.entries(loadSaved(workflowId)).map(([nodeId, s]) =>
        [nodeId, { ...s, status: 'done', progress: 1 } satisfies InputUpload]),
    ))
  const controllers = useRef(new Map<string, AbortController>())

  const removeUpload = useCallback((nodeId: string) => {
    controllers.current.get(nodeId)?.abort()
    controllers.current.delete(nodeId)
    setSaved(workflowId, nodeId, null)
    setUploads((prev) => {
      const next = { ...prev }
      delete next[nodeId]
      return next
    })
  }, [workflowId])

  const startUpload = useCallback((nodeId: string, file: File) => {
    controllers.current.get(nodeId)?.abort()
    const controller = new AbortController()
    controllers.current.set(nodeId, controller)
    setSaved(workflowId, nodeId, null)

    const base = { fileName: file.name, file }
    const set = (value: InputUpload) => {
      // ignore late results from an upload that was cancelled or replaced
      if (controllers.current.get(nodeId) !== controller || controller.signal.aborted) return
      setUploads((prev) => ({ ...prev, [nodeId]: value }))
    }

    let progress = 0
    set({ ...base, status: 'uploading', progress })
    uploadFile(file, uploaderId, {
      signal: controller.signal,
      onProgress: (p) => { progress = p; set({ ...base, status: 'uploading', progress }) },
    }).then(
      (saved) => {
        if (controller.signal.aborted) return
        setSaved(workflowId, nodeId, { fileID: saved.fileID, fileName: file.name })
        set({ ...base, status: 'done', progress: 1, fileID: saved.fileID })
      },
      (err: unknown) => {
        const error = err instanceof Error ? err.message : 'Upload failed'
        set({ ...base, status: 'error', progress, error })
      },
    )
  }, [workflowId, uploaderId])

  const retryUpload = useCallback((nodeId: string) => {
    const file = uploads[nodeId]?.file
    if (file) startUpload(nodeId, file)
  }, [uploads, startUpload])

  const restoreWorkflowFiles = useCallback(async (
    files: ReadonlyArray<{ nodeID: string; fileID: string }>,
    signal?: AbortSignal,
  ) => {
    const restored = await Promise.all(files.map(async ({ nodeID, fileID }) => {
      const file = await api<{ originalFileName: string }>(
        `/api/files/${fileID}`,
        { signal },
      )
      return [nodeID, { fileID, fileName: file.originalFileName }] as const
    }))

    for (const [nodeID, file] of restored) {
      setSaved(workflowId, nodeID, file)
    }

    setUploads((previous) => ({
      ...previous,
      ...Object.fromEntries(restored.map(([nodeID, file]) => [
        nodeID,
        { ...file, status: 'done' as const, progress: 1 },
      ])),
    }))
  }, [workflowId])

  const remapNodeIDs = useCallback((nodeIDs: Readonly<Record<string, string>>) => {
    setUploads((previous) => {
      const next = { ...previous }
      for (const [oldID, newID] of Object.entries(nodeIDs)) {
        if (oldID !== newID && next[oldID]) {
          next[newID] = next[oldID]
          delete next[oldID]
        }
      }
      return next
    })

    const saved = loadSaved(workflowId)
    let changed = false
    for (const [oldID, newID] of Object.entries(nodeIDs)) {
      if (oldID !== newID && saved[oldID]) {
        saved[newID] = saved[oldID]
        delete saved[oldID]
        changed = true
      }
    }
    if (changed) {
      try {
        localStorage.setItem(storageKey(workflowId), JSON.stringify(saved))
      } catch {
        /* storage unavailable: backend still retains the file bindings */
      }
    }
  }, [workflowId])

  // Forget restored files the server no longer has (e.g. after a database reset).
  useEffect(() => {
    const check = new AbortController()
    for (const [nodeId, s] of Object.entries(loadSaved(workflowId))) {
      api(`/api/files/${s.fileID}`, { signal: check.signal }).catch((err: unknown) => {
        if (!check.signal.aborted && err instanceof ApiError && err.status === 404) removeUpload(nodeId)
      })
    }
    return () => check.abort()
  }, [workflowId, removeUpload])

  // Leaving the editor stops running uploads. Choosing the same file again resumes.
  useEffect(() => {
    const running = controllers.current
    return () => running.forEach((c) => c.abort())
  }, [])

  return {
    uploads,
    startUpload,
    retryUpload,
    removeUpload,
    restoreWorkflowFiles,
    remapNodeIDs,
  }
}