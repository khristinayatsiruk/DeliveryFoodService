import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { adminApi } from '../../api/adminEndpoints'
import { BarChart } from '../../components/BarChart'
import { useToast } from '../../components/Toasts'
import { ErrorState, Spinner } from '../../components/ui'
import { errorMessage } from '../../lib/errors'
import { formatDateTime } from '../../lib/format'
import { useAsync } from '../../lib/useAsync'
import { daysAgo, formatValue } from './adminFormat'

const presets = [
  { label: 'Сьогодні', days: 0 },
  { label: '7 днів', days: 6 },
  { label: '30 днів', days: 29 },
  { label: '90 днів', days: 89 }
]

export function AdminReportsPage() {
  const toast = useToast()
  const [params, setParams] = useSearchParams()
  const descriptors = useAsync(() => adminApi.reports(), [])
  const code = params.get('type') ?? 'sales'
  const from = params.get('from') ?? daysAgo(29)
  const to = params.get('to') ?? daysAgo(0)
  const report = useAsync(() => adminApi.report(code, from, to), [code, from, to])
  const [exporting, setExporting] = useState(false)

  const set = (changes: Record<string, string>) => {
    const next = new URLSearchParams(params)
    Object.entries(changes).forEach(([k, v]) => next.set(k, v))
    setParams(next, { replace: true })
  }

  const exportCsv = async () => {
    setExporting(true)
    try {
      await adminApi.exportReport(code, from, to)
    } catch (e) {
      toast.error(errorMessage(e))
    } finally {
      setExporting(false)
    }
  }

  const data = report.data
  const chart = data?.chart
  const chartData = chart && data
    ? data.rows.slice(0, 20).map(r => ({ label: formatValue(r[chart.labelKey], data.columns.find(c => c.key === chart.labelKey)?.type ?? 'text'), value: Number(r[chart.valueKey] ?? 0) }))
    : []

  return (
    <div className="admin-page">
      <div className="admin-head">
        <h1>Звіти</h1>
        <button className="btn" disabled={exporting || !data} onClick={() => void exportCsv()}>⬇ Експорт CSV</button>
      </div>

      <div className="tabs">
        {(descriptors.data ?? []).map(d => (
          <button key={d.code} className={d.code === code ? 'active' : ''} onClick={() => set({ type: d.code })}>{d.title}</button>
        ))}
      </div>

      <div className="toolbar">
        <div className="chips">
          {presets.map(p => {
            const active = from === daysAgo(p.days) && to === daysAgo(0)
            return <button key={p.label} className={`chip ${active ? 'active' : ''}`} onClick={() => set({ from: daysAgo(p.days), to: daysAgo(0) })}>{p.label}</button>
          })}
        </div>
        <label className="inline-field">з <input type="date" value={from} max={to} onChange={e => e.target.value && set({ from: e.target.value })} /></label>
        <label className="inline-field">по <input type="date" value={to} min={from} onChange={e => e.target.value && set({ to: e.target.value })} /></label>
      </div>

      {report.error ? <ErrorState message={report.error.message} onRetry={report.reload} />
        : !data ? <Spinner />
        : (
          <div className={report.loading ? 'loading-fade' : ''}>
            <p className="muted">{data.description}</p>
            <div className="kpis">
              {data.summary.map(m => (
                <div key={m.title} className="kpi card"><span>{m.title}</span><strong>{formatValue(m.value, m.type)}</strong></div>
              ))}
            </div>
            {chart && (
              <section className="card">
                <h3>{chart.title}</h3>
                <BarChart data={chartData} format={v => formatValue(v, chart.valueType)} />
              </section>
            )}
            <div className="card table-card">
              <table className="table">
                <thead><tr>{data.columns.map(c => <th key={c.key} className={c.type === 'text' || c.type === 'date' ? '' : 'num'}>{c.title}</th>)}</tr></thead>
                <tbody>
                  {data.rows.length === 0 ? (
                    <tr><td colSpan={data.columns.length} className="muted">За обраний період даних немає.</td></tr>
                  ) : data.rows.map((r, i) => (
                    <tr key={i}>{data.columns.map(c => <td key={c.key} className={c.type === 'text' || c.type === 'date' ? '' : 'num'}>{formatValue(r[c.key], c.type)}</td>)}</tr>
                  ))}
                </tbody>
              </table>
            </div>
            <p className="muted small">Сформовано {formatDateTime(data.generatedAt)}</p>
          </div>
        )}
    </div>
  )
}
