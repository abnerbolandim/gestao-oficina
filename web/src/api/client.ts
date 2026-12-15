export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

type Problem = {
  title?: string
  errors?: Record<string, string[]>
}

type RequestOptions = {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  signal?: AbortSignal
}

const fixedMessages: Record<number, string> = {
  403: 'Seu perfil não tem permissão para fazer isso.',
  429: 'Muitas tentativas seguidas. Espere um minuto e tente de novo.',
}

const fallbackMessage = 'Algo deu errado. Tente de novo em instantes.'

let token: string | null = null
let onUnauthorized: () => void = () => {}

export function setToken(value: string | null) {
  token = value
}

export function setUnauthorizedHandler(handler: () => void) {
  onUnauthorized = handler
}

export function wakeServer() {
  fetch('/api/health/live').catch(() => {})
}

export function isServerAsleep(error: unknown) {
  return error instanceof ApiError && (error.status === 0 || error.status >= 502)
}

export async function api<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'
  if (token) headers.Authorization = `Bearer ${token}`

  let response: Response
  try {
    response = await fetch(`/api${path}`, {
      method: options.method ?? 'GET',
      headers,
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
      signal: options.signal,
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error
    throw new ApiError(0, 'Não foi possível falar com o servidor. Confira se a API está ligada.')
  }

  if (response.status === 401 && token) onUnauthorized()
  if (!response.ok) throw new ApiError(response.status, await readProblem(response))
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

async function readProblem(response: Response): Promise<string> {
  const fixed = fixedMessages[response.status]
  if (fixed) return fixed
  if (response.status >= 500) return fallbackMessage

  try {
    const problem = (await response.json()) as Problem
    const firstError = problem.errors ? Object.values(problem.errors).flat()[0] : undefined
    return firstError ?? problem.title ?? fallbackMessage
  } catch {
    return fallbackMessage
  }
}
