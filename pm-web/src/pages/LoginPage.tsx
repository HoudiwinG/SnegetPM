import { useEffect, useState, type FormEvent } from 'react'
import { Navigate } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'

type OidcConfig = {
  enabled: boolean
  authority?: string | null
  clientId?: string | null
}

const REMEMBER_FLAG_KEY = 'sneget_pms_remember_login'
const REMEMBER_LOGIN_KEY = 'sneget_pms_saved_login'
const REMEMBER_PASSWORD_KEY = 'sneget_pms_saved_password'

function loadRemembered(): { login: string; password: string; remember: boolean } {
  try {
    if (localStorage.getItem(REMEMBER_FLAG_KEY) !== '1') {
      return { login: '', password: '', remember: false }
    }
    return {
      login: localStorage.getItem(REMEMBER_LOGIN_KEY) ?? '',
      password: localStorage.getItem(REMEMBER_PASSWORD_KEY) ?? '',
      remember: true,
    }
  } catch {
    return { login: '', password: '', remember: false }
  }
}

function persistRemember(remember: boolean, login: string, password: string) {
  try {
    if (remember) {
      localStorage.setItem(REMEMBER_FLAG_KEY, '1')
      localStorage.setItem(REMEMBER_LOGIN_KEY, login)
      localStorage.setItem(REMEMBER_PASSWORD_KEY, password)
    } else {
      localStorage.removeItem(REMEMBER_FLAG_KEY)
      localStorage.removeItem(REMEMBER_LOGIN_KEY)
      localStorage.removeItem(REMEMBER_PASSWORD_KEY)
    }
  } catch {
    /* ignore quota / private mode */
  }
}

export function LoginPage() {
  const saved = loadRemembered()
  const { user, login, loading, isHead, isSpecialist, isPm, isAdmin } = useAuth()
  const [loginName, setLoginName] = useState(saved.login)
  const [password, setPassword] = useState(saved.password)
  const [remember, setRemember] = useState(saved.remember)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [oidc, setOidc] = useState<OidcConfig | null>(null)

  useEffect(() => {
    void api<OidcConfig>('/api/auth/oidc/config')
      .then(setOidc)
      .catch(() => setOidc({ enabled: false }))
  }, [])

  if (!loading && user) {
    if (isAdmin) return <Navigate to="/admin" replace />
    if (isSpecialist) return <Navigate to="/specialist" replace />
    if (isHead) return <Navigate to="/head" replace />
    if (isPm) return <Navigate to="/pm/projects" replace />
    if (user.roles.some((r) => r.role === 'Director')) return <Navigate to="/pm/plan" replace />
    return <Navigate to="/other" replace />
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await login(loginName, password)
      persistRemember(remember, loginName.trim(), password)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Ошибка входа')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-page">
      <form className="login-card" onSubmit={onSubmit}>
        <h1>Менеджер задач</h1>
        <p className="muted">Вход в систему</p>
        <label>
          Логин
          <input
            value={loginName}
            onChange={(e) => setLoginName(e.target.value)}
            autoComplete="username"
          />
        </label>
        <label>
          Пароль
          <input
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password"
          />
        </label>
        <label className="remember-row">
          <input
            type="checkbox"
            checked={remember}
            onChange={(e) => {
              const next = e.target.checked
              setRemember(next)
              if (!next) persistRemember(false, '', '')
            }}
          />
          Запомнить данные для входа
        </label>
        {error && <p className="error">{error}</p>}
        <button type="submit" className="primary" disabled={busy}>
          Войти
        </button>
        {oidc?.enabled && oidc.authority && (
          <p className="muted tip">
            AD/OIDC: настройте SPA на Authority {oidc.authority}, затем обмен токена через /api/auth/oidc/exchange
          </p>
        )}
      </form>
    </div>
  )
}
