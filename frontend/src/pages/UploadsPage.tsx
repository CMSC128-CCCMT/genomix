import { useEffect, useRef, useState, type ChangeEvent } from 'react'
import { useAuth } from '../auth/useAuth'
import { api } from '../api/client'
import { uploadFile } from '../api/uploads'

interface UploadedFile {
  fileID: string
  originalFileName: string
  format: string
  size: number
  createdAt: string
}

function formatFileSize(size: number) {
  if (size < 1024) return `${size} B`
  if (size < 1024 * 1024) return `${(size / 1024).toFixed(1)} KB`
  if (size < 1024 * 1024 * 1024) return `${(size / (1024 * 1024)).toFixed(1)} MB`
  return `${(size / (1024 * 1024 * 1024)).toFixed(1)} GB`
}

function getErrorMessage(error: unknown) {
  return error instanceof Error ? error.message : 'An unexpected error occurred.'
}

export default function UploadsPage() {
  const { user } = useAuth()
  const fileInput = useRef<HTMLInputElement>(null)
  const [files, setFiles] = useState<UploadedFile[]>([])
  const [query, setQuery] = useState('')
  const [reloadKey, setReloadKey] = useState(0)
  const [loading, setLoading] = useState(true)
  const [listError, setListError] = useState('')
  const [uploadError, setUploadError] = useState('')
  const [uploadingFile, setUploadingFile] = useState('')
  const [uploadProgress, setUploadProgress] = useState(0)

  useEffect(() => {
    const controller = new AbortController()

    async function loadFiles() {
      setLoading(true)
      setListError('')
      try {
        const result = await api<UploadedFile[]>('/api/files', { signal: controller.signal })
        setFiles(result)
      } catch (error) {
        if (!controller.signal.aborted) setListError(getErrorMessage(error))
      } finally {
        if (!controller.signal.aborted) setLoading(false)
      }
    }

    void loadFiles()
    return () => controller.abort()
  }, [reloadKey])

  async function handleFileSelection(event: ChangeEvent<HTMLInputElement>) {
    const selectedFiles = Array.from(event.currentTarget.files ?? [])
    event.currentTarget.value = ''
    if (selectedFiles.length === 0) return
    if (!user) {
      setUploadError('You need to be signed in to upload files.')
      return
    }

    setUploadError('')
    let uploadedAny = false
    let currentFileName = selectedFiles[0].name
    try {
      for (const file of selectedFiles) {
        currentFileName = file.name
        setUploadingFile(file.name)
        setUploadProgress(0)
        await uploadFile(file, user.userID, {
          onProgress: (progress) => setUploadProgress(progress),
        })
        uploadedAny = true
      }
    } catch (error) {
      setUploadError(`Could not upload ${currentFileName}: ${getErrorMessage(error)}`)
    } finally {
      setUploadingFile('')
      if (uploadedAny) setReloadKey((key) => key + 1)
    }
  }

  const normalizedQuery = query.trim().toLowerCase()
  const shownFiles = files.filter((file) =>
    !normalizedQuery ||
    file.originalFileName.toLowerCase().includes(normalizedQuery) ||
    file.format.toLowerCase().includes(normalizedQuery),
  )

  return (
    <div className="uploads-page">
      <header className="workflows-heading">
        <div className="workflows-heading-copy">
          <p className="workflows-eyebrow">Genomix workspace</p>
          <h1>Your uploads</h1>
          <p>Upload and find files saved in this workspace.</p>
        </div>
        <input
          type="search"
          className="workflows-search"
          placeholder="Search files…"
          aria-label="Search files"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
        />
      </header>

      <section className="uploads-library" aria-label="Uploaded files">
        <div className="uploads-toolbar">
          <div>
            <h2>Files</h2>
            <p>{files.length} {files.length === 1 ? 'file' : 'files'} in this workspace</p>
          </div>
          <input
            ref={fileInput}
            className="uploads-file-input"
            type="file"
            multiple
            onChange={(event) => void handleFileSelection(event)}
            aria-label="Choose files to upload"
            disabled={Boolean(uploadingFile)}
          />
          <button
            type="button"
            className="wf-edit uploads-button"
            onClick={() => fileInput.current?.click()}
            disabled={Boolean(uploadingFile)}
          >
            {uploadingFile ? 'Uploading…' : 'Upload files'}
          </button>
        </div>

        {uploadingFile && (
          <div className="uploads-progress" role="status" aria-live="polite">
            <span>Uploading {uploadingFile}</span>
            <progress value={uploadProgress} max={1} aria-label={`Upload progress: ${Math.round(uploadProgress * 100)}%`} />
            <span>{Math.round(uploadProgress * 100)}%</span>
          </div>
        )}
        {uploadError && <p className="uploads-error" role="alert">{uploadError}</p>}

        {loading ? (
          <p className="uploads-message" role="status">Loading files…</p>
        ) : listError ? (
          <div className="uploads-message uploads-error" role="alert">
            <p>Could not load files: {listError}</p>
            <button type="button" className="uploads-retry" onClick={() => setReloadKey((key) => key + 1)}>
              Try again
            </button>
          </div>
        ) : shownFiles.length === 0 ? (
          <p className="uploads-message">
            {normalizedQuery ? `No files match “${query}”.` : 'No files uploaded yet. Upload files to get started.'}
          </p>
        ) : (
          <ul className="uploads-list">
            {shownFiles.map((file) => (
              <li className="uploads-row" key={file.fileID}>
                <span className="uploads-file-icon" aria-hidden="true">
                  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round">
                    <path d="M13 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V10z" />
                    <path d="M13 3v7h7M8 15h8M8 18h6" />
                  </svg>
                </span>
                <div className="uploads-file-details">
                  <strong title={file.originalFileName}>{file.originalFileName}</strong>
                  <span>{file.format || 'File'} · {formatFileSize(file.size)}</span>
                </div>
                <time className="uploads-date" dateTime={file.createdAt}>
                  {new Date(file.createdAt).toLocaleDateString()}
                </time>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  )
}
