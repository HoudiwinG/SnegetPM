import type { ReactNode } from 'react'
import { NavLink } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { GlobalSearch } from './GlobalSearch'
import { NotificationsBell } from './NotificationsBell'

type Props = {
  subtitle?: string
  extraActions?: ReactNode
}

export function TopBar({ subtitle, extraActions }: Props) {
  const { user, logout, isHead, isSpecialist, isPm, isAdmin } = useAuth()
  const isDirector = !!user?.roles.some((r) => r.role === 'Director')
  const showProjects = isPm || isAdmin || isDirector
  const showCharts = isPm || isAdmin || isDirector

  return (
    <header className="topbar">
      <div className="brand-block">
        <div className="brand">Менеджер задач</div>
        <div className="user-line">
          {user?.displayName}
          {isAdmin && !subtitle ? ' · Админ' : ''}
          {subtitle ? ` · ${subtitle}` : ''}
        </div>
      </div>

      <GlobalSearch />

      {extraActions}

      <div className="top-actions">
        <NotificationsBell />

        <nav className="role-nav" aria-label="Разделы">
          {isAdmin && (
            <NavLink to="/admin" className={({ isActive }) => (isActive ? 'active' : '')}>
              Админ
            </NavLink>
          )}
          {isSpecialist && (
            <NavLink to="/specialist" className={({ isActive }) => (isActive ? 'active' : '')}>
              Специалист
            </NavLink>
          )}
          {isHead && (
            <NavLink to="/head" className={({ isActive }) => (isActive ? 'active' : '')}>
              Начальник
            </NavLink>
          )}
          {showProjects && (
            <NavLink to="/pm/projects" className={({ isActive }) => (isActive ? 'active' : '')}>
              Проекты
            </NavLink>
          )}
          {showCharts && (
            <NavLink to="/pm/plan" className={({ isActive }) => (isActive ? 'active' : '')}>
              Графики
            </NavLink>
          )}
          {isDirector && (
            <NavLink to="/pm/pulse" className={({ isActive }) => (isActive ? 'active' : '')}>
              Узкие места
            </NavLink>
          )}
          <NavLink to="/mobile" className={({ isActive }) => (isActive ? 'active' : '')}>
            Mobile
          </NavLink>
        </nav>

        <button type="button" className="ghost" onClick={logout}>
          Выйти
        </button>
      </div>
    </header>
  )
}
