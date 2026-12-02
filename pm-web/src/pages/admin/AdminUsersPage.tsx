import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import { useAuth } from '../../auth/AuthContext'
import { ROLE_OPTIONS, roleLabel } from '../../i18n/labels'

type RoleRow = {
  id: string
  role: string
  scopeDepartmentId?: string | null
  scopeCode?: string | null
  basis?: string
  validFrom?: string
  validTo?: string | null
  revokedAt?: string | null
  grantedAt?: string
}

type DeptRow = {
  departmentId: string
  code: string
  name?: string
  isPrimary: boolean
  isActive?: boolean
}

type AdminUser = {
  id: string
  login: string
  displayName: string
  email: string
  isActive: boolean
  createdAt?: string
  isLocal?: boolean
  departments: DeptRow[]
  roles: RoleRow[]
  openTasks?: number
  completedTasks?: number
}

type AdminDept = { id: string; code: string; name: string; isActive: boolean }
type AccessRoleOpt = {
  id: string
  code: string
  name: string
  requiresDepartmentScope: boolean
  isActive: boolean
}
type AccessRoleAssign = {
  id: string
  accessRoleId: string
  roleCode: string
  roleName: string
  scopeDepartmentId?: string | null
  scopeCode?: string | null
}

const ALL_ROLES = ROLE_OPTIONS

export function AdminUsersPage() {
  const { beginImpersonation, user: me } = useAuth()
  const [users, setUsers] = useState<AdminUser[]>([])
  const [deps, setDeps] = useState<AdminDept[]>([])
  const [accessRoles, setAccessRoles] = useState<AccessRoleOpt[]>([])
  const [accessAssigns, setAccessAssigns] = useState<AccessRoleAssign[]>([])
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [detail, setDetail] = useState<AdminUser | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [info, setInfo] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const [role, setRole] = useState<string>('Specialist')
  const [scopeDeptId, setScopeDeptId] = useState('')
  const [memberDeptId, setMemberDeptId] = useState('')
  const [memberPrimary, setMemberPrimary] = useState(false)
  const [accessRoleId, setAccessRoleId] = useState('')
  const [accessScopeDeptId, setAccessScopeDeptId] = useState('')

  const load = useCallback(async () => {
    const [u, d, ar] = await Promise.all([
      api<AdminUser[]>('/api/admin/users'),
      api<AdminDept[]>('/api/admin/departments'),
      api<AccessRoleOpt[]>('/api/admin/access-roles'),
    ])
    setUsers(u)
    setDeps(d.filter((x) => x.isActive))
    setAccessRoles(ar.filter((x) => x.isActive))
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  const openUser = useCallback(async (id: string) => {
    setSelectedId(id)
    setInfo(null)
    const [d, assigns] = await Promise.all([
      api<AdminUser>(`/api/admin/users/${id}`),
      api<AccessRoleAssign[]>(`/api/admin/users/${id}/access-roles`),
    ])
    setDetail(d)
    setAccessAssigns(assigns)
  }, [])

  async function refreshDetail() {
    if (!selectedId) return
    await load()
    await openUser(selectedId)
  }

  async function deleteLocalUser() {
    if (!detail) return
    if (!window.confirm(`Удалить локальную учётную запись «${detail.login}»?`)) return
    setBusy(true)
    setError(null)
    setInfo(null)
    try {
      const res = await api<{ removed: boolean; deactivated: boolean; message?: string; login: string }>(
        `/api/admin/users/${detail.id}`,
        { method: 'DELETE' },
      )
      if (res.removed) {
        setDetail(null)
        setSelectedId(null)
        setAccessAssigns([])
        await load()
        setInfo(`Учётная запись «${res.login}» удалена`)
      } else {
        await refreshDetail()
        setInfo(res.message ?? 'Учётная запись отключена')
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function grantRole() {
    if (!detail) return
    setBusy(true)
    setError(null)
    try {
      const needsScope = role === 'Specialist' || role === 'DepartmentHead'
      await api('/api/admin/roles', {
        method: 'POST',
        body: JSON.stringify({
          userId: detail.id,
          role,
          scopeDepartmentId: needsScope ? scopeDeptId || null : null,
          basis: 'Admin UI',
        }),
      })
      await refreshDetail()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function revokeRole(roleId: string) {
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/roles/${roleId}`, { method: 'DELETE' })
      await refreshDetail()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function addMembership() {
    if (!detail || !memberDeptId) return
    setBusy(true)
    setError(null)
    try {
      await api('/api/admin/memberships', {
        method: 'POST',
        body: JSON.stringify({
          userId: detail.id,
          departmentId: memberDeptId,
          isPrimary: memberPrimary,
        }),
      })
      await refreshDetail()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function removeMembership(departmentId: string) {
    if (!detail) return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/memberships?userId=${detail.id}&departmentId=${departmentId}`, {
        method: 'DELETE',
      })
      await refreshDetail()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function toggleActive() {
    if (!detail) return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/users/${detail.id}`, {
        method: 'PUT',
        body: JSON.stringify({ isActive: !detail.isActive }),
      })
      await refreshDetail()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function impersonate() {
    if (!detail) return
    setBusy(true)
    setError(null)
    try {
      await beginImpersonation(detail.id)
      window.location.href = '/'
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
      setBusy(false)
    }
  }

  async function grantAccessRole() {
    if (!detail || !accessRoleId) return
    setBusy(true)
    setError(null)
    try {
      const selected = accessRoles.find((r) => r.id === accessRoleId)
      await api('/api/admin/access-role-assignments', {
        method: 'POST',
        body: JSON.stringify({
          userId: detail.id,
          accessRoleId,
          scopeDepartmentId: selected?.requiresDepartmentScope ? accessScopeDeptId || null : null,
          basis: 'Admin UI',
        }),
      })
      await refreshDetail()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function revokeAccessRole(assignmentId: string) {
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/access-role-assignments/${assignmentId}`, { method: 'DELETE' })
      await refreshDetail()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  const needsScope = role === 'Specialist' || role === 'DepartmentHead'
  const selectedAccessRole = accessRoles.find((r) => r.id === accessRoleId)
  const canDelete =
    !!detail?.isLocal && detail.id !== me?.id && detail.login !== me?.login

  return (
    <section className="admin-split">
      <div>
        <h1>Пользователи</h1>
        {error && <p className="error">{error}</p>}
        {info && <p className="muted">{info}</p>}

        <p className="muted tip">Локальные учётные записи отключены. Разрешён только встроенный admin и пользователи LDAP/OIDC.</p>

        <div className="table-wrap">
          <table className="data-table users-table">
            <thead>
              <tr>
                <th>Логин</th>
                <th>Имя</th>
                <th>Тип</th>
                <th>Роли</th>
                <th>Отделы</th>
                <th title="Открытых задач">Откр.</th>
              </tr>
            </thead>
            <tbody>
              {users.map((u) => {
                const rolesText = u.roles.map((r) => roleLabel(r.role)).join(', ') || '—'
                const deptsText = u.departments.map((d) => d.code).join(', ') || '—'
                return (
                  <tr
                    key={u.id}
                    className={selectedId === u.id ? 'click-row selected' : 'click-row'}
                    onClick={() => void openUser(u.id)}
                  >
                    <td title={u.login}>
                      <strong>{u.login}</strong>
                      {!u.isActive && <span className="muted"> · откл.</span>}
                    </td>
                    <td title={u.displayName}>{u.displayName}</td>
                    <td className="muted">{u.isLocal ? 'локальный' : 'LDAP'}</td>
                    <td className="muted" title={rolesText}>
                      {rolesText}
                    </td>
                    <td className="muted" title={deptsText}>
                      {deptsText}
                    </td>
                    <td title={`Открытых задач: ${u.openTasks ?? 0}`}>{u.openTasks ?? 0}</td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      </div>

      <div className="panel">
        {!detail ? (
          <p className="muted">Выберите пользователя</p>
        ) : (
          <>
            <h2>
              {detail.displayName}{' '}
              <span className="muted">({detail.login})</span>
            </h2>
            <p className="muted">
              {detail.email} · {detail.isActive ? 'активен' : 'отключён'} ·{' '}
              {detail.isLocal ? 'локальный' : 'LDAP'} · задач открыто: {detail.openTasks ?? 0}
              {detail.completedTasks != null ? ` · закрыто: ${detail.completedTasks}` : ''}
            </p>

            <div className="actions">
              <button type="button" className="primary" disabled={busy} onClick={() => void impersonate()}>
                Войти в аккаунт
              </button>
              <button type="button" disabled={busy} onClick={() => void toggleActive()}>
                {detail.isActive ? 'Отключить' : 'Включить'}
              </button>
              {canDelete && (
                <button type="button" className="danger-text" disabled={busy} onClick={() => void deleteLocalUser()}>
                  Удалить
                </button>
              )}
            </div>

            <h3>Роли доступа</h3>
            <ul className="tree-list">
              {accessAssigns.map((a) => (
                <li key={a.id}>
                  <strong>{a.roleCode}</strong> — {a.roleName}
                  {a.scopeCode ? ` @ ${a.scopeCode}` : ' (глобально)'}
                  <button
                    type="button"
                    className="ghost danger-text"
                    disabled={busy}
                    onClick={() => void revokeAccessRole(a.id)}
                  >
                    Отозвать
                  </button>
                </li>
              ))}
              {accessAssigns.length === 0 && <li className="muted">Нет назначенных ролей доступа</li>}
            </ul>
            <div className="inline-form">
              <select value={accessRoleId} onChange={(e) => setAccessRoleId(e.target.value)}>
                <option value="">Роль…</option>
                {accessRoles.map((r) => (
                  <option key={r.id} value={r.id}>
                    {r.code} — {r.name}
                  </option>
                ))}
              </select>
              {selectedAccessRole?.requiresDepartmentScope && (
                <select value={accessScopeDeptId} onChange={(e) => setAccessScopeDeptId(e.target.value)}>
                  <option value="">Отдел (область)…</option>
                  {deps.map((d) => (
                    <option key={d.id} value={d.id}>
                      {d.code}
                    </option>
                  ))}
                </select>
              )}
              <button
                type="button"
                disabled={
                  busy || !accessRoleId || (selectedAccessRole?.requiresDepartmentScope && !accessScopeDeptId)
                }
                onClick={() => void grantAccessRole()}
              >
                Назначить роль доступа
              </button>
            </div>

            <h3>Системные роли</h3>
            <ul className="tree-list">
              {detail.roles
                .filter((r) => !r.revokedAt)
                .map((r) => (
                  <li key={r.id}>
                    <strong>{roleLabel(r.role)}</strong>
                    {r.scopeCode ? ` @ ${r.scopeCode}` : ' (глобально)'}
                    <button type="button" className="ghost danger-text" disabled={busy} onClick={() => void revokeRole(r.id)}>
                      Отозвать
                    </button>
                  </li>
                ))}
            </ul>
            <div className="inline-form">
              <select value={role} onChange={(e) => setRole(e.target.value)}>
                {ALL_ROLES.map((r) => (
                  <option key={r} value={r}>
                    {roleLabel(r)}
                  </option>
                ))}
              </select>
              {needsScope && (
                <select value={scopeDeptId} onChange={(e) => setScopeDeptId(e.target.value)}>
                  <option value="">Отдел (область)…</option>
                  {deps.map((d) => (
                    <option key={d.id} value={d.id}>
                      {d.code}
                    </option>
                  ))}
                </select>
              )}
              <button type="button" disabled={busy || (needsScope && !scopeDeptId)} onClick={() => void grantRole()}>
                Выдать роль
              </button>
            </div>

            <h3>Отделы</h3>
            <ul className="tree-list">
              {detail.departments
                .filter((d) => d.isActive !== false)
                .map((d) => (
                  <li key={d.departmentId}>
                    <strong>{d.code}</strong>
                    {d.isPrimary ? ' · основной' : ''}
                    <button
                      type="button"
                      className="ghost danger-text"
                      disabled={busy}
                      onClick={() => void removeMembership(d.departmentId)}
                    >
                      Отключить
                    </button>
                  </li>
                ))}
            </ul>
            <div className="inline-form">
              <select value={memberDeptId} onChange={(e) => setMemberDeptId(e.target.value)}>
                <option value="">Отдел…</option>
                {deps.map((d) => (
                  <option key={d.id} value={d.id}>
                    {d.code} — {d.name}
                  </option>
                ))}
              </select>
              <label className="muted">
                <input type="checkbox" checked={memberPrimary} onChange={(e) => setMemberPrimary(e.target.checked)} />{' '}
                основной
              </label>
              <button type="button" disabled={busy || !memberDeptId} onClick={() => void addMembership()}>
                Подключить
              </button>
            </div>
          </>
        )}
      </div>
    </section>
  )
}
