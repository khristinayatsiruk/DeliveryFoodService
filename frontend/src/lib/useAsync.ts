import { useCallback, useEffect, useRef, useState, type DependencyList } from 'react'
import { ApiError } from '../api/client'
import { translate } from './errors'

export function useAsync<T>(loader: () => Promise<T>, deps: DependencyList) {
  const [data, setData] = useState<T | undefined>(undefined)
  const [error, setError] = useState<ApiError | null>(null)
  const [loading, setLoading] = useState(true)
  const version = useRef(0)

  const load = useCallback(async () => {
    const current = ++version.current
    setLoading(true)
    setError(null)
    try {
      const result = await loader()
      if (current === version.current) setData(result)
    } catch (e) {
      if (current === version.current) setError(e instanceof ApiError ? new ApiError(e.status, translate(e.message), e.fieldErrors) : new ApiError(0, 'Щось пішло не так.'))
    } finally {
      if (current === version.current) setLoading(false)
    }
  }, deps)

  useEffect(() => {
    void load()
  }, [load])

  return { data, error, loading, reload: load, setData }
}
