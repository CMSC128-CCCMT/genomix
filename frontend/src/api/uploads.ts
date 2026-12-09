// uploads.ts - chunked, resumable file uploads

// Chunked, resumable file upload. Order of calls:
//   POST /api/files/uploads -> PUT each chunk -> POST .../complete
// A resumed upload asks GET .../missing-chunks and only sends those.
import { api, ApiError } from './client'

export interface FileSummary {
  fileID: string
  originalFileName: string
  format: string
  size: number
}

interface UploadSession {
  uploadID: string
  chunkSize: number
  chunkCount: number
  expiredAt: string
}

const CHUNK_ATTEMPTS = 3

// Sessions in use right now, so two uploads of the same file don't share one.
const busy = new Set<string>()

const resumeKey = (file: File, uploaderId: string) =>
  `genomix.upload.${uploaderId}.${file.size}.${file.lastModified}.${file.name}`

function loadSession(key: string): UploadSession | null {
  try {
    const raw = localStorage.getItem(key)
    const session = raw ? (JSON.parse(raw) as UploadSession) : null
    return session && Date.parse(session.expiredAt) > Date.now() ? session : null
  } catch {
    return null
  }
}

function storeSession(key: string, session: UploadSession | null) {
  try {
    if (session) localStorage.setItem(key, JSON.stringify(session))
    else localStorage.removeItem(key)
  } catch {
    /* storage unavailable: the upload still works, it just can't resume */
  }
}

// 403 = another user's session, 404 = unknown, 409 = expired or already completed
const sessionIsDead = (err: unknown) =>
  err instanceof ApiError && [403, 404, 409].includes(err.status)

function wait(ms: number, signal?: AbortSignal) {
  return new Promise<void>((resolve, reject) => {
    signal?.throwIfAborted()
    const onAbort = () => { clearTimeout(timer); reject(signal!.reason) }
    const timer = setTimeout(() => { signal?.removeEventListener('abort', onAbort); resolve() }, ms)
    signal?.addEventListener('abort', onAbort, { once: true })
  })
}

/** Retries only network errors and 5xx. Re-sending a chunk just replaces it. */
async function putChunk(url: string, body: Blob, signal?: AbortSignal) {
  for (let attempt = 1; ; attempt++) {
    try {
      await api<void>(url, {
        method: 'PUT',
        headers: { 'Content-Type': 'application/octet-stream' },
        body,
        signal,
      })
      return
    } catch (err) {
      const temporary = err instanceof ApiError && (err.status === 0 || err.status >= 500)
      if (!temporary || attempt >= CHUNK_ATTEMPTS) throw err
      await wait(attempt * 1000, signal)
    }
  }
}

export async function uploadFile(
  file: File,
  uploaderId: string,
  { signal, onProgress }: { signal?: AbortSignal; onProgress?: (fraction: number) => void } = {},
): Promise<FileSummary> {
  const key = resumeKey(file, uploaderId)
  const shared = busy.has(key)
  if (!shared) busy.add(key)
  const query = `?uploaderId=${encodeURIComponent(uploaderId)}`
  const forget = () => { if (!shared) storeSession(key, null) }

  try {
    let session = shared ? null : loadSession(key)
    let pending: number[] = []

    if (session) {
      try {
        const res = await api<{ missingChunks: number[] }>(
          `/api/files/uploads/${session.uploadID}/missing-chunks${query}`, { signal })
        pending = res.missingChunks
      } catch (err) {
        if (!sessionIsDead(err)) throw err
        forget()
        session = null
      }
    }

    if (!session) {
      session = await api<UploadSession>('/api/files/uploads', {
        method: 'POST',
        body: JSON.stringify({ uploaderID: uploaderId, fileName: file.name, fileSize: file.size }),
        signal,
      })
      if (!shared) storeSession(key, session)
      pending = Array.from({ length: session.chunkCount }, (_, i) => i)
    }

    const { uploadID, chunkSize } = session
    // slice() only references the file, so the whole file is never read into memory
    const chunk = (i: number) => file.slice(i * chunkSize, Math.min((i + 1) * chunkSize, file.size))
    let sent = file.size - pending.reduce((sum, i) => sum + chunk(i).size, 0)
    onProgress?.(sent / file.size)

    try {
      for (const i of pending) {
        const body = chunk(i)
        await putChunk(`/api/files/uploads/${uploadID}/chunks/${i}${query}`, body, signal)
        sent += body.size
        onProgress?.(sent / file.size)
      }
      const saved = await api<FileSummary>(
        `/api/files/uploads/${uploadID}/complete${query}`, { method: 'POST', signal })
      forget()
      return saved
    } catch (err) {
      if (sessionIsDead(err)) forget() // next retry starts a fresh session
      throw err
    }
  } finally {
    if (!shared) busy.delete(key)
  }
}