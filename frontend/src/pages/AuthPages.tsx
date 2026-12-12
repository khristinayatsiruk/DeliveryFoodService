import { useState, type FormEvent } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { useToast } from '../components/Toasts'
import { errorMessage } from '../lib/errors'

function useRedirectTarget() {
  const location = useLocation()
  return (location.state as { from?: string } | null)?.from ?? '/'
}

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const toast = useToast()
  const target = useRedirectTarget()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setError(null)
    try {
      const user = await login(email.trim(), password)
      toast.success(`Вітаємо, ${user.fullName.split(' ')[0]}!`)
      navigate(user.role === 'Admin' && target === '/' ? '/admin' : target, { replace: true })
    } catch (err) {
      setError(err instanceof ApiError && err.status === 401 ? 'Невірний email або пароль.' : errorMessage(err, 'Не вдалося увійти.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="auth-page">
      <form className="card auth-card" onSubmit={submit}>
        <h1>Вхід</h1>
        <p className="muted">Увійдіть, щоб оформлювати замовлення та накопичувати бонуси.</p>
        {error && <div className="alert alert-error">{error}</div>}
        <label className="field">
          <span>Email</span>
          <input type="email" autoComplete="email" required value={email} onChange={e => setEmail(e.target.value)} />
        </label>
        <label className="field">
          <span>Пароль</span>
          <input type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} />
        </label>
        <button className="btn btn-primary btn-block" disabled={busy}>{busy ? 'Входимо…' : 'Увійти'}</button>
        <p className="muted center">Ще немає акаунта? <Link to="/register" state={{ from: target }}>Зареєструватися</Link></p>
      </form>
    </div>
  )
}

export function RegisterPage() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const toast = useToast()
  const target = useRedirectTarget()
  const [form, setForm] = useState({ fullName: '', email: '', phone: '', password: '', confirm: '' })
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [busy, setBusy] = useState(false)

  const set = (key: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement>) => setForm(f => ({ ...f, [key]: e.target.value }))

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const local: Record<string, string> = {}
    if (form.fullName.trim().length < 2) local.fullName = 'Вкажіть імʼя.'
    if (form.password.length < 8) local.password = 'Пароль має містити щонайменше 8 символів.'
    if (form.password !== form.confirm) local.confirm = 'Паролі не збігаються.'
    setErrors(local)
    if (Object.keys(local).length) return

    setBusy(true)
    try {
      await register({ fullName: form.fullName.trim(), email: form.email.trim(), phone: form.phone.trim() || null, password: form.password })
      toast.success('Акаунт створено. Смачних замовлень!')
      navigate(target, { replace: true })
    } catch (err) {
      if (err instanceof ApiError && err.status === 409) setErrors({ email: 'Користувач з таким email уже існує.' })
      else if (err instanceof ApiError && Object.keys(err.fieldErrors).length) {
        setErrors(Object.fromEntries(Object.entries(err.fieldErrors).map(([k, v]) => [k.charAt(0).toLowerCase() + k.slice(1), v[0]])))
      } else setErrors({ form: errorMessage(err, 'Не вдалося зареєструватися.') })
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="auth-page">
      <form className="card auth-card" onSubmit={submit} noValidate>
        <h1>Реєстрація</h1>
        <p className="muted">Після першого замовлення почнуть нараховуватися бонуси.</p>
        {errors.form && <div className="alert alert-error">{errors.form}</div>}
        <label className="field">
          <span>Імʼя та прізвище</span>
          <input autoComplete="name" value={form.fullName} onChange={set('fullName')} />
          {errors.fullName && <small className="error">{errors.fullName}</small>}
        </label>
        <label className="field">
          <span>Email</span>
          <input type="email" autoComplete="email" value={form.email} onChange={set('email')} />
          {errors.email && <small className="error">{errors.email}</small>}
        </label>
        <label className="field">
          <span>Телефон <em className="muted">(необовʼязково)</em></span>
          <input type="tel" autoComplete="tel" placeholder="+380…" value={form.phone} onChange={set('phone')} />
          {errors.phone && <small className="error">{errors.phone}</small>}
        </label>
        <div className="grid-2">
          <label className="field">
            <span>Пароль</span>
            <input type="password" autoComplete="new-password" value={form.password} onChange={set('password')} />
            {errors.password && <small className="error">{errors.password}</small>}
          </label>
          <label className="field">
            <span>Повторіть пароль</span>
            <input type="password" autoComplete="new-password" value={form.confirm} onChange={set('confirm')} />
            {errors.confirm && <small className="error">{errors.confirm}</small>}
          </label>
        </div>
        <button className="btn btn-primary btn-block" disabled={busy}>{busy ? 'Створюємо…' : 'Створити акаунт'}</button>
        <p className="muted center">Вже є акаунт? <Link to="/login" state={{ from: target }}>Увійти</Link></p>
      </form>
    </div>
  )
}
