import { useCallback, useEffect, useMemo, useState } from 'react'
import { api } from '../../api/client'

type Permission = { id: string; key: string; group: string; name: string; description?: string | null }
type AccessRole = {
  id: string
  code: string
  name: string
  description?: string | null
  isSystem: boolean
  isActive: boolean
  requiresDepartmentScope: boolean
  builtInSystemRole?: string | null
  permissionKeys: string[]
  assignmentCount?: number
}

export function AdminRolesPage() {
  const [roles, setRoles] = useState<AccessRole[]>([])
  const [perms, setPerms] = useState<Permission[]>([])
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [detail, setDetail] = useState<AccessRole | null>(null)
  const [selectedKeys, setSelectedKeys] = useState<Set<string>>(new Set())
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const [code, setCode] = useState('')
  const [name, setName] = useState('')
  const [description, setDescription] = useState('')
  const [requiresScope, setRequiresScope] = useState(false)
  const [editName, setEditName] = useState('')
  const [editDescription, setEditDescription] = useState('')

  const load = useCallback(async () => {
    const [r, p] = await Promise.all([
      api<AccessRole[]>('/api/admin/access-roles'),
      api<Permission[]>('/api/admin/permissions'),
    ])
    setRoles(r)
    setPerms(p)
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  const openRole = useCallback(async (id: string) => {
    setSelectedId(id)
    const d = await api<AccessRole>(`/api/admin/access-roles/${id}`)
    setDetail(d)
    setEditName(d.name)
    setEditDescription(d.description ?? '')
    setSelectedKeys(new Set(d.permissionKeys ?? []))
  }, [])

  const groups = useMemo(() => {
    const map = new Map<string, Permission[]>()
    for (const p of perms) {
      const list = map.get(p.group) ?? []
      list.push(p)
      map.set(p.group, list)
    }
    return [...map.entries()]
  }, [perms])

  function toggleKey(key: string) {
    setSelectedKeys((prev) => {
      const next = new Set(prev)
      if (next.has(key)) next.delete(key)
      else next.add(key)
      return next
    })
  }

  async function createRole() {
    setBusy(true)
    setError(null)
    try {
      const created = await api<{ id: string }>('/api/admin/access-roles', {
        method: 'POST',
        body: JSON.stringify({
          code,
          name,
          description: description || null,
          requiresDepartmentScope: requiresScope,
          permissionKeys: [...selectedKeys],
        }),
      })
      setCode('')
      setName('')
      setDescription('')
      setRequiresScope(false)
      await load()
      await openRole(created.id)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function saveRole() {
    if (!detail) return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/access-roles/${detail.id}`, {
        method: 'PUT',
        body: JSON.stringify({
          name: editName,
          description: editDescription,
          permissionKeys: [...selectedKeys],
          requiresDepartmentScope: detail.isSystem ? undefined : detail.requiresDepartmentScope,
        }),
      })
      await load()
      await openRole(detail.id)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function deactivateRole() {
    if (!detail || detail.isSystem) return
    if (!confirm(`Деактивировать роль ${detail.code}?`)) return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/access-roles/${detail.id}`, {
        method: 'PUT',
        body: JSON.stringify({ isActive: false }),
      })
      await load()
      await openRole(detail.id)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function activateRole() {
    if (!detail || detail.isSystem) return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/access-roles/${detail.id}`, {
        method: 'PUT',
        body: JSON.stringify({ isActive: true }),
      })
      await load()
      await openRole(detail.id)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function deleteRole() {
    if (!detail || detail.isSystem) return
    if (
      !confirm(
        `Полностью удалить роль «${detail.code}»? Назначения пользователям и права роли будут сняты. Действие необратимо.`,
      )
    )
      return
    setBusy(true)
    setError(null)
    try {
      await api(`/api/admin/access-roles/${detail.id}`, { method: 'DELETE' })
      setDetail(null)
      setSelectedId(null)
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="admin-split">
      <div>
        <h1>Роли и права</h1>
        {error && <p className="error">{error}</p>}

        <div className="panel">
          <h3>Новая роль</h3>
          <div className="inline-form">
            <input placeholder="CODE" value={code} onChange={(e) => setCode(e.target.value)} />
            <input placeholder="Название" value={name} onChange={(e) => setName(e.target.value)} />
            <input placeholder="Описание" value={description} onChange={(e) => setDescription(e.target.value)} />
            <label className="muted">
              <input type="checkbox" checked={requiresScope} onChange={(e) => setRequiresScope(e.target.checked)} />{' '}
              нужен отдел (область)
            </label>
            <button type="button" className="primary" disabled={busy || !code.trim() || !name.trim()} onClick={() => void createRole()}>
              Создать
            </button>
          </div>
          <p className="muted">Права для новой роли можно отметить справа после создания или сразу в редакторе выбранной роли.</p>
        </div>

        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Код</th>
                <th>Название</th>
                <th>Прав</th>
                <th>Область</th>
                <th>Тип</th>
              </tr>
            </thead>
            <tbody>
              {roles.map((r) => (
                <tr
                  key={r.id}
                  className={selectedId === r.id ? 'click-row selected' : 'click-row'}
                  onClick={() => void openRole(r.id)}
                >
                  <td>
                    <strong>{r.code}</strong>
                    {!r.isActive && <span className="muted"> · откл.</span>}
                  </td>
                  <td>{r.name}</td>
                  <td>{r.permissionKeys?.length ?? 0}</td>
                  <td>{r.requiresDepartmentScope ? 'отдел' : 'глобально'}</td>
                  <td>{r.isSystem ? 'системная' : 'пользовательская'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="panel">
        {!detail ? (
          <p className="muted">Выберите роль, чтобы изменить права</p>
        ) : (
          <>
            <h2>
              {detail.code}{' '}
              <span className="muted">{detail.isSystem ? 'системная' : 'пользовательская'}</span>
            </h2>
            <div className="inline-form">
              <input value={editName} onChange={(e) => setEditName(e.target.value)} />
              <input value={editDescription} onChange={(e) => setEditDescription(e.target.value)} placeholder="Описание" />
              <button type="button" className="primary" disabled={busy} onClick={() => void saveRole()}>
                Сохранить права
              </button>
              {!detail.isSystem && (
                <>
                  {detail.isActive ? (
                    <button type="button" className="danger-text" disabled={busy} onClick={() => void deactivateRole()}>
                      Деактивировать
                    </button>
                  ) : (
                    <button type="button" disabled={busy} onClick={() => void activateRole()}>
                      Активировать
                    </button>
                  )}
                  <button type="button" className="danger-text" disabled={busy} onClick={() => void deleteRole()}>
                    Удалить
                  </button>
                </>
              )}
            </div>
            <p className="muted">
              Отметьте права доступа. Для системных ролей (начальник/специалист/…) изменения влияют на всех пользователей с
              этой ролью.
            </p>

            {groups.map(([group, list]) => (
              <div key={group} style={{ marginBottom: '0.85rem' }}>
                <h3>{group}</h3>
                <div className="stack">
                  {list.map((p) => (
                    <label key={p.key} className="muted" style={{ display: 'flex', gap: '0.5rem', alignItems: 'flex-start' }}>
                      <input
                        type="checkbox"
                        checked={selectedKeys.has(p.key)}
                        onChange={() => toggleKey(p.key)}
                      />
                      <span>
                        <strong>{p.name}</strong>
                        <br />
                        <span className="muted">{p.key}</span>
                        {p.description ? <> — {p.description}</> : null}
                      </span>
                    </label>
                  ))}
                </div>
              </div>
            ))}
          </>
        )}
      </div>
    </section>
  )
}
