const BASE_URL: string = import.meta.env.VITE_API_URL ?? 'http://localhost:5000'

export class ApiError extends Error {
  status: number
  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

// Every backend call goes through here. Components never call fetch directly.
export async function api<T>(path: string, init?: RequestInit): Promise<T> {
  let res: Response
  try {
    res = await fetch(`${BASE_URL}${path}`, {
      ...init,
      headers: { 'Content-Type': 'application/json', ...init?.headers },
    })
  } catch (err) {
    if (init?.signal?.aborted) throw err // cancelled on purpose, not a server problem
    throw new ApiError(0, 'Cannot reach the server')
  }
  if (!res.ok) {
    let message = res.statusText || `Request failed (${res.status})`
    try {
      const body = (await res.json()) as { message?: string }
      if (body.message) message = body.message
    } catch { /* body was not JSON */ }
    throw new ApiError(res.status, message)
  }
  // Some endpoints (e.g. chunk PUT) answer 204 with no body. Call those as api<void>().
  const text = await res.text()
  return (text ? JSON.parse(text) : undefined) as T
}