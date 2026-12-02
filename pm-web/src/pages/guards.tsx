import { Navigate, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { useEffect, useState } from 'react'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { roleLabel } from '../i18n/labels'

function homeFor(flags: {
  isAdmin: boolean
  isSpecialist: boolean
  isHead: boolean
  isPm: boolean
  isDirector?: boolean
}) {
  if (flags.isAdmin) return '/admin'
  if (flags.isSpecialist) return '/specialist'
  if (flags.isHead) return '/head'
  if (flags.isPm) return '/pm/projects'
  if (flags.isDirector) return '/pm/plan'
  return '/other'
}

export function RequireAuth({ role }: { role?: 'specialist' | 'head' | 'pm' | 'admin' }) {
  const { user, loading, isHead, isSpecialist, isPm, isAdmin } = useAuth()
  const location = useLocation()
  const isDirector = !!user?.roles.some((r) => r.role === 'Director')

  if (loading) return <div className="pad">Загрузка…</div>
  if (!user) return <Navigate to="/login" replace state={{ from: location }} />

  const flags = { isAdmin, isSpecialist, isHead, isPm, isDirector }

  if (role === 'admin' && !isAdmin) {
    return <Navigate to={homeFor(flags)} replace />
  }
  if (role === 'specialist' && !isSpecialist) {
    return <Navigate to={homeFor(flags)} replace />
  }
  if (role === 'head' && !isHead) {
    return <Navigate to={homeFor(flags)} replace />
  }
  if (role === 'pm' && !isPm && !isAdmin && !isDirector) {
    return <Navigate to={homeFor(flags)} replace />
  }

  return <Outlet />
}

export function HomeRedirect() {
  const { loading, user, isHead, isSpecialist, isPm, isAdmin } = useAuth()
  const isDirector = !!user?.roles.some((r) => r.role === 'Director')
  if (loading) return <div className="pad">Загрузка…</div>
  if (!user) return <Navigate to="/login" replace />
  return <Navigate to={homeFor({ isAdmin, isSpecialist, isHead, isPm, isDirector })} replace />
}

export function OtherRolesPage() {
  const { user, logout, loading, isPm, isAdmin } = useAuth()
  const navigate = useNavigate()
  const [sla, setSla] = useState<{ onTimePercent: number; completedOvertime: number; overdueOpen: number } | null>(null)
  const isDirector = !!user?.roles.some((r) => r.role === 'Director' || r.role === 'Admin')

  useEffect(() => {
    if (!isDirector) {
      setSla(null)
      return
    }
    void api<{ onTimePercent: number; completedOvertime: number; overdueOpen: number }>('/api/reports/sla/org')
      .then(setSla)
      .catch(() => setSla(null))
  }, [isDirector])

  if (loading) return <div className="pad">Загрузка…</div>
  if (!user) return <Navigate to="/login" replace />

  function onLogout() {
    logout()
    navigate('/login', { replace: true })
  }

  return (
    <div className="pad">
      <h1>Менеджер задач</h1>
      <p>
        Пользователь <strong>{user.displayName}</strong> ({user.roles.map((r) => roleLabel(r.role)).join(', ') || 'без ролей'})
      </p>
      {sla && (
        <div className="stats">
          <div>
            <span>Орг. % в срок</span>
            <strong>{sla.onTimePercent}%</strong>
          </div>
          <div>
            <span>Просрочено</span>
            <strong>{sla.overdueOpen}</strong>
          </div>
          <div>
            <span>Сверхурочно</span>
            <strong>{sla.completedOvertime}</strong>
          </div>
        </div>
      )}
      <p className="muted">Экраны специалиста/начальника для этой роли не применимы.</p>
      {isAdmin && (
        <p>
          <a href="/admin">Открыть панель администратора</a>
        </p>
      )}
      {(isPm || isAdmin || isDirector) && (
        <p>
          <a href="/pm/projects">Открыть проекты</a>
          {' · '}
          <a href="/pm/plan">Графики (план проекта)</a>
        </p>
      )}      <button type="button" onClick={onLogout}>
        Выйти
      </button>
    </div>
  )
}
