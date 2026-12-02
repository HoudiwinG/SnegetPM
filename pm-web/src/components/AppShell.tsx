import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import { TopBar } from './TopBar'

type ShellProps = {
  mode: 'specialist' | 'head' | 'admin'
  links: { to: string; label: string; badge?: number }[]
  onCreate?: () => void
  createLabel?: string
}

export function AppShell({ mode, links, onCreate, createLabel }: ShellProps) {
  const { user, departments, activeDepartmentId, setActiveDepartmentId, isImpersonating, endImpersonation } = useAuth()
  const activeCode = departments.find((d) => d.id === activeDepartmentId)?.code

  const filteredDeps =
    mode === 'admin'
      ? []
      : mode === 'head'
        ? departments.filter((d) => user?.roles.some((r) => r.role === 'DepartmentHead' && r.scopeDepartmentId === d.id))
        : departments.filter((d) => user?.roles.some((r) => r.role === 'Specialist' && r.scopeDepartmentId === d.id))

  return (
    <div className="shell">
      {isImpersonating && (
        <div className="impersonation-banner">
          Вы вошли под пользователем <strong>{user?.login}</strong>
          <button type="button" onClick={() => void endImpersonation()}>
            Вернуться в админку
          </button>
        </div>
      )}

      <TopBar
        extraActions={
          <>
            {filteredDeps.length > 0 && (
              <label className="dept-switch">
                Отдел
                <select
                  value={activeDepartmentId ?? ''}
                  onChange={(e) => setActiveDepartmentId(e.target.value)}
                >
                  {filteredDeps.map((d) => (
                    <option key={d.id} value={d.id}>
                      {d.code}
                    </option>
                  ))}
                </select>
              </label>
            )}
            {onCreate && (
              <button type="button" className="primary" onClick={onCreate}>
                {createLabel}
              </button>
            )}
          </>
        }
      />

      <div className="subbar">
        <nav className="tabs">
          {links.map((l) => (
            <NavLink key={l.to} to={l.to} end={l.to.split('/').length <= 3} className={({ isActive }) => (isActive ? 'tab active' : 'tab')}>
              {l.label}
              {l.badge ? <span className="tab-badge">{l.badge}</span> : null}
            </NavLink>
          ))}
        </nav>
        {activeCode && mode !== 'admin' && <span className="context-pill">Контекст: {activeCode}</span>}
      </div>

      <main className="content">
        <Outlet />
      </main>
    </div>
  )
}
