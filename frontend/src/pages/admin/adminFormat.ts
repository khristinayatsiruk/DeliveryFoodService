import type { ReportValueType } from '../../api/adminTypes'
import { formatMoney } from '../../lib/format'

const date = new Intl.DateTimeFormat('uk-UA', { day: 'numeric', month: 'short' })

export const vehicleLabels: Record<string, string> = { Bicycle: 'Велосипед', Scooter: 'Скутер', Car: 'Авто' }
export const vehicleEmoji: Record<string, string> = { Bicycle: '🚲', Scooter: '🛵', Car: '🚗' }
export const roleLabels: Record<string, string> = { Customer: 'Клієнт', Admin: 'Адмін', Courier: 'Кур’єр' }

export function formatValue(value: string | number | null | undefined, type: ReportValueType) {
  if (value === null || value === undefined) return '—'
  switch (type) {
    case 'money':
      return formatMoney(Number(value))
    case 'percent':
      return `${Number(value).toLocaleString('uk-UA', { maximumFractionDigits: 1 })}%`
    case 'rating':
      return Number(value) > 0 ? `★ ${Number(value).toFixed(2)}` : '—'
    case 'date':
      return date.format(new Date(`${value}T00:00:00`))
    case 'number':
      return Number(value).toLocaleString('uk-UA')
    default:
      return String(value)
  }
}

export const isoDate = (d: Date) => {
  const local = new Date(d.getTime() - d.getTimezoneOffset() * 60000)
  return local.toISOString().slice(0, 10)
}

export const daysAgo = (n: number) => {
  const d = new Date()
  d.setDate(d.getDate() - n)
  return isoDate(d)
}
