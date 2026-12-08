import { createContext, useCallback, useContext, useMemo, useState, type ReactNode } from 'react'

type ToastKind = 'info' | 'success' | 'error'

interface Toast {
  id: number
  kind: ToastKind
  title?: string
  message: string
}

interface ToastApi {
  show: (message: string, kind?: ToastKind, title?: string) => void
  success: (message: string) => void
  error: (message: string) => void
}

const ToastContext = createContext<ToastApi | null>(null)

let nextId = 1

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([])

  const dismiss = useCallback((id: number) => setToasts(list => list.filter(t => t.id !== id)), [])

  const show = useCallback((message: string, kind: ToastKind = 'info', title?: string) => {
    const id = nextId++
    setToasts(list => [...list.slice(-3), { id, kind, title, message }])
    window.setTimeout(() => dismiss(id), kind === 'error' ? 6000 : 4500)
  }, [dismiss])

  const api = useMemo<ToastApi>(() => ({
    show,
    success: message => show(message, 'success'),
    error: message => show(message, 'error')
  }), [show])

  return (
    <ToastContext.Provider value={api}>
      {children}
      <div className="toasts" role="status" aria-live="polite">
        {toasts.map(t => (
          <div key={t.id} className={`toast toast-${t.kind}`} onClick={() => dismiss(t.id)}>
            {t.title && <strong>{t.title}</strong>}
            <span>{t.message}</span>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}

export function useToast() {
  const ctx = useContext(ToastContext)
  if (!ctx) throw new Error('ToastProvider is missing')
  return ctx
}
