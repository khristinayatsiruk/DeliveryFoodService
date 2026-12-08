import { Link } from 'react-router-dom'
import { EmptyState } from '../components/ui'

export function NotFoundPage() {
  return (
    <EmptyState icon="🥡" title="Сторінку не знайдено">
      <p>Можливо, її зʼїли. Поверніться до каталогу.</p>
      <Link to="/" className="btn btn-primary">На головну</Link>
    </EmptyState>
  )
}
