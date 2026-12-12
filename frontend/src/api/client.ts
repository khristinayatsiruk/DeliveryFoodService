export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, message: string, fieldErrors: Record<string, string[]> = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

type TokenSource = () => string | null
type UnauthorizedHandler = () => void

let tokenSource: TokenSource = () => null
let onUnauthorized: UnauthorizedHandler = () => {}

export function configureApi(source: TokenSource, unauthorized: UnauthorizedHandler) {
  tokenSource = source
  onUnauthorized = unauthorized
}

type Query = Record<string, string | number | boolean | string[] | null | undefined>

function buildUrl(path: string, query?: Query) {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value === undefined || value === null || value === '' || value === false) continue
    if (Array.isArray(value)) value.forEach(v => params.append(key, v))
    else params.append(key, String(value))
  }
  const qs = params.toString()
  return qs ? `${path}?${qs}` : path
}

async function readError(response: Response) {
  const fallback = response.status >= 500 ? 'Сервер тимчасово недоступний.' : `Помилка ${response.status}`
  try {
    const problem = await response.json()
    const errors: Record<string, string[]> = problem.errors ?? {}
    const first = Object.values(errors)[0]?.[0]
    return new ApiError(response.status, problem.detail ?? first ?? problem.title ?? fallback, errors)
  } catch {
    return new ApiError(response.status, fallback)
  }
}

export async function request<T>(method: string, path: string, options: { body?: unknown; query?: Query } = {}): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  const token = tokenSource()
  if (token) headers.Authorization = `Bearer ${token}`
  if (options.body !== undefined) headers['Content-Type'] = 'application/json'

  let response: Response
  try {
    response = await fetch(buildUrl(path, options.query), {
      method,
      headers,
      body: options.body === undefined ? undefined : JSON.stringify(options.body)
    })
  } catch {
    throw new ApiError(0, 'Немає зʼєднання з сервером.')
  }

  if (response.status === 401 && token) onUnauthorized()
  if (!response.ok) throw await readError(response)
  if (response.status === 204) return undefined as T

  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

export const http = {
  get: <T>(path: string, query?: Query) => request<T>('GET', path, { query }),
  post: <T>(path: string, body?: unknown) => request<T>('POST', path, { body: body ?? {} }),
  put: <T>(path: string, body?: unknown) => request<T>('PUT', path, { body }),
  patch: <T>(path: string, body?: unknown) => request<T>('PATCH', path, { body }),
  del: <T>(path: string) => request<T>('DELETE', path)
}

export async function download(path: string, query?: Query) {
  const headers: Record<string, string> = {}
  const token = tokenSource()
  if (token) headers.Authorization = `Bearer ${token}`
  const response = await fetch(buildUrl(path, query), { headers })
  if (!response.ok) throw await readError(response)
  const disposition = response.headers.get('Content-Disposition') ?? ''
  const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)?.[1] ?? 'report.csv'
  const url = URL.createObjectURL(await response.blob())
  const link = document.createElement('a')
  link.href = url
  link.download = decodeURIComponent(name)
  link.click()
  URL.revokeObjectURL(url)
}
