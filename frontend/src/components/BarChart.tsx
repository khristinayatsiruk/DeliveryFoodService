export interface BarDatum {
  label: string
  value: number
}

export function BarChart({ data, format, height = 220 }: { data: BarDatum[]; format: (v: number) => string; height?: number }) {
  if (data.length === 0) return <p className="muted">Немає даних для графіка.</p>
  const max = Math.max(...data.map(d => d.value), 1)
  const vertical = data.length <= 14 && data.every(d => d.label.length <= 12)

  if (!vertical) {
    return (
      <div className="hbars">
        {data.map(d => (
          <div key={d.label} className="hbar">
            <span className="hbar-label" title={d.label}>{d.label}</span>
            <div className="hbar-track"><span style={{ width: `${(d.value / max) * 100}%` }} /></div>
            <span className="hbar-value">{format(d.value)}</span>
          </div>
        ))}
      </div>
    )
  }

  return (
    <div className="vbars" style={{ height }}>
      {data.map(d => (
        <div key={d.label} className="vbar" title={`${d.label}: ${format(d.value)}`}>
          <span className="vbar-value">{d.value > 0 ? format(d.value) : ''}</span>
          <div className="vbar-track"><span style={{ height: `${(d.value / max) * 100}%` }} /></div>
          <span className="vbar-label">{d.label}</span>
        </div>
      ))}
    </div>
  )
}
