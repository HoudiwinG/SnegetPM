import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import { roleLabel } from '../../i18n/labels'

type AdminDept = {
  id: string
  code: string
  name: string
  isActive: boolean
  memberCount?: number
  openTasks?: number
}

type Member = {
  userId: string
  login: string
  displayName: string
  email: string
  isPrimary: boolean
  roles: { id: string; role: string; scopeDepartmentId?: string | null; scopeCode?: string | null }[]
  openTasks: number
}

type AdminUser = { id: string; login: string; displayName: string }

export function AdminDepartmentsPage() {
  const [deps, setDeps] = useState<AdminDept[]>([])
  const [users, setUsers] = useState<AdminUser[]>([])
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [members, setMembers] = useState<Member[]>([])
  const [selectedDept, setSelectedDept] = useState<AdminDept | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const [code, setCode] = useState('')
  const [name, setName] = useState('')
  const [editName, setEditName] = useState('')
  const [attachUserId, setAttachUserId] = useState('')

  const load = useCallback(async () => {
    const [d, u] = await Promise.all([
      api<AdminDept[]>('/api/admin/departments'),
      api<AdminUser[]>('/api/admin/users'),
    ])
    setDeps(d)
    setUsers(u)
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  const openDept = useCallback(async (id: string) => {
    setSelectedId(id)
    const data = await api<{ department: AdminDept; members: Member[] }>(`/api/admin/departments/${id}`)
    setSelectedDept(data.department)
    setMembers(data.members)
    setEditName(data.department.name)
  }, [])

  async function refreshSelected() {
    await load()
    if (selectedId) await openDept(selectedId)
  }

  async function createDept() {
    setBusy(true)
    setError(null)
    try {
      const created = await api<AdminDept>('/api/admin/departments', {
        method: 'POST',
        body: JSON.stringify({ code, name }),
      })
      setCode('')
      setName('')
      await load()
      await openDept(created.id)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function saveDept() {
    if (!selectedDept) return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/departments/${selectedDept.id}`, {
        method: 'PUT',
        body: JSON.stringify({ name: editName }),
      })
      await refreshSelected()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function deactivateDept() {
    if (!selectedDept) return
    if (!confirm(`Деактивировать отдел ${selectedDept.code}?`)) return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/departments/${selectedDept.id}`, {
        method: 'PUT',
        body: JSON.stringify({ isActive: false }),
      })
      await refreshSelected()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function deleteDept() {
    if (!selectedDept) return
    if (
      !confirm(
        `Полностью удалить отдел «${selectedDept.code}»? Это действие необратимо. Если есть задачи или переводы — удаление будет отклонено.`,
      )
    )
      return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/departments/${selectedDept.id}`, { method: 'DELETE' })
      setSelectedDept(null)
      setSelectedId(null)
      setMembers([])
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function activateDept() {
    if (!selectedDept) return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/departments/${selectedDept.id}`, {
        method: 'PUT',
        body: JSON.stringify({ isActive: true }),
      })
      await refreshSelected()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function attachUser() {
    if (!selectedDept || !attachUserId) return
    setBusy(true)
    setError(null)
    try {
      await api('/api/admin/memberships', {
        method: 'POST',
        body: JSON.stringify({
          userId: attachUserId,
          departmentId: selectedDept.id,
          isPrimary: false,
        }),
      })
      setAttachUserId('')
      await refreshSelected()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function detachUser(userId: string) {
    if (!selectedDept) return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/memberships?userId=${userId}&departmentId=${selectedDept.id}`, {
        method: 'DELETE',
      })
      await refreshSelected()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="admin-split">
      <div>
        <h1>Отделы</h1>
        {error && <p className="error">{error}</p>}

        <div className="panel">
          <h3>Новый отдел</h3>
          <div className="inline-form">
            <input placeholder="CODE" value={code} onChange={(e) => setCode(e.target.value)} />
            <input placeholder="Название" value={name} onChange={(e) => setName(e.target.value)} />
            <button type="button" className="primary" disabled={busy || !code.trim() || !name.trim()} onClick={() => void createDept()}>
              Создать
            </button>
          </div>
        </div>

        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Код</th>
                <th>Название</th>
                <th>Участники</th>
                <th>Открытые задачи</th>
                <th>Статус</th>
              </tr>
            </thead>
            <tbody>
              {deps.map((d) => (
                <tr
                  key={d.id}
                  className={selectedId === d.id ? 'click-row selected' : 'click-row'}
                  onClick={() => void openDept(d.id)}
                >
                  <td>
                    <strong>{d.code}</strong>
                  </td>
                  <td>{d.name}</td>
                  <td>{d.memberCount ?? '—'}</td>
                  <td>{d.openTasks ?? '—'}</td>
                  <td>{d.isActive ? 'активен' : 'откл.'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="panel">
        {!selectedDept ? (
          <p className="muted">Выберите отдел</p>
        ) : (
          <>
            <h2>
              {selectedDept.code}{' '}
              <span className="muted">{selectedDept.isActive ? '' : '(деактивирован)'}</span>
            </h2>
            <div className="inline-form">
              <input value={editName} onChange={(e) => setEditName(e.target.value)} />
              <button type="button" disabled={busy} onClick={() => void saveDept()}>
                Сохранить
              </button>
              {selectedDept.isActive ? (
                <button type="button" className="danger-text" disabled={busy} onClick={() => void deactivateDept()}>
                  Деактивировать
                </button>
              ) : (
                <button type="button" disabled={busy} onClick={() => void activateDept()}>
                  Активировать
                </button>
              )}
              <button type="button" className="danger-text" disabled={busy} onClick={() => void deleteDept()}>
                Удалить
              </button>
            </div>

            <h3>Участники и права</h3>
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Пользователь</th>
                    <th>Роли в отделе / глобально</th>
                    <th>Открытых</th>
                    <th />
                  </tr>
                </thead>
                <tbody>
                  {members.map((m) => (
                    <tr key={m.userId}>
                      <td>
                        <strong>{m.login}</strong>
                        <div className="muted">{m.displayName}</div>
                        {m.isPrimary && <span className="muted">основной</span>}
                      </td>
                      <td className="muted">
                        {m.roles.length
                          ? m.roles.map((r) => `${roleLabel(r.role)}${r.scopeCode ? `@${r.scopeCode}` : ''}`).join(', ')
                          : '—'}
                      </td>
                      <td>{m.openTasks}</td>
                      <td>
                        <button type="button" className="ghost danger-text" disabled={busy} onClick={() => void detachUser(m.userId)}>
                          Отключить
                        </button>
                      </td>
                    </tr>
                  ))}
                  {members.length === 0 && (
                    <tr>
                      <td colSpan={4} className="muted">
                        Нет участников
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>

            <h3>Подключить пользователя</h3>
            <div className="inline-form">
              <select value={attachUserId} onChange={(e) => setAttachUserId(e.target.value)}>
                <option value="">Пользователь…</option>
                {users.map((u) => (
                  <option key={u.id} value={u.id}>
                    {u.login} ({u.displayName})
                  </option>
                ))}
              </select>
              <button type="button" disabled={busy || !attachUserId} onClick={() => void attachUser()}>
                Подключить
              </button>
            </div>
          </>
        )}
      </div>
    </section>
  )
}
