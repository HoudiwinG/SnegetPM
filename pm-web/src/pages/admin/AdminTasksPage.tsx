import { useCallback, useEffect, useMemo, useState } from 'react'
import { api } from '../../api/client'
import type { BoardTask } from '../../api/types'
import { TaskDrawer } from '../../components/TaskDrawer'
import { TASK_STATUS_OPTIONS, taskStatusLabel } from '../../i18n/labels'

type AdminTask = BoardTask & {
  departmentId: string
  departmentCode?: string | null
  createdAt?: string
  completedAt?: string | null
}

type AdminDept = { id: string; code: string; name: string; isActive: boolean }
type AdminUser = { id: string; login: string; displayName: string }

export function AdminTasksPage() {
  const [tasks, setTasks] = useState<AdminTask[]>([])
  const [deps, setDeps] = useState<AdminDept[]>([])
  const [users, setUsers] = useState<AdminUser[]>([])
  const [error, setError] = useState<string | null>(null)
  const [selected, setSelected] = useState<string | null>(null)

  const [departmentId, setDepartmentId] = useState('')
  const [userId, setUserId] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [status, setStatus] = useState('')

  useEffect(() => {
    void Promise.all([
      api<AdminDept[]>('/api/admin/departments'),
      api<AdminUser[]>('/api/admin/users'),
    ])
      .then(([d, u]) => {
        setDeps(d)
        setUsers(u)
      })
      .catch((e: Error) => setError(e.message))
  }, [])

  const load = useCallback(async () => {
    const qs = new URLSearchParams()
    if (departmentId) qs.set('departmentId', departmentId)
    if (userId) qs.set('userId', userId)
    if (from) qs.set('from', new Date(from).toISOString())
    if (to) qs.set('to', new Date(to).toISOString())
    if (status) qs.set('status', status)
    const data = await api<{ tasks: AdminTask[] }>(`/api/admin/tasks?${qs}`)
    setTasks(data.tasks)
  }, [departmentId, userId, from, to, status])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  const byDept = useMemo(() => {
    const map = new Map<string, number>()
    for (const t of tasks) map.set(t.departmentCode ?? '?', (map.get(t.departmentCode ?? '?') ?? 0) + 1)
    return [...map.entries()].sort((a, b) => a[0].localeCompare(b[0]))
  }, [tasks])

  return (
    <section className="page-fill">
      <h1>Задачи всех отделов</h1>
      <div className="filters">
        <select value={departmentId} onChange={(e) => setDepartmentId(e.target.value)}>
          <option value="">Отдел: все</option>
          {deps.map((d) => (
            <option key={d.id} value={d.id}>
              {d.code} — {d.name}
            </option>
          ))}
        </select>
        <select value={userId} onChange={(e) => setUserId(e.target.value)}>
          <option value="">Пользователь: все</option>
          {users.map((u) => (
            <option key={u.id} value={u.id}>
              {u.login} ({u.displayName})
            </option>
          ))}
        </select>
        <label className="muted">
          С{' '}
          <input type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
        </label>
        <label className="muted">
          По{' '}
          <input type="date" value={to} onChange={(e) => setTo(e.target.value)} />
        </label>
        <select value={status} onChange={(e) => setStatus(e.target.value)}>
          <option value="">Статус: все</option>
          {TASK_STATUS_OPTIONS.map((s) => (
            <option key={s} value={s}>
              {taskStatusLabel(s)}
            </option>
          ))}
        </select>
      </div>

      {error && <p className="error">{error}</p>}

      <div className="stats">
        <div>
          <span>Всего</span>
          <strong>{tasks.length}</strong>
        </div>
        {byDept.slice(0, 6).map(([code, n]) => (
          <div key={code}>
            <span>{code}</span>
            <strong>{n}</strong>
          </div>
        ))}
      </div>

      <div className="page-fill-scroll">
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Отдел</th>
                <th>Задача</th>
                <th>Статус</th>
                <th>Приоритет</th>
                <th>Исполнитель</th>
                <th>Создана</th>
                <th>Срок</th>
              </tr>
            </thead>
            <tbody>
              {tasks.map((t) => (
                <tr key={t.id} className="click-row" onClick={() => setSelected(t.id)}>
                  <td>{t.departmentCode}</td>
                  <td>
                    <strong>{t.title}</strong>
                    {t.parentTaskId ? <span className="muted"> · подзадача</span> : null}
                  </td>
                  <td>{taskStatusLabel(t.status)}</td>
                  <td>{t.priority}</td>
                  <td>{t.assignee ?? '—'}</td>
                  <td>{t.createdAt ? new Date(t.createdAt).toLocaleDateString() : '—'}</td>
                  <td>{t.dueAt ? new Date(t.dueAt).toLocaleDateString() : '—'}</td>
                </tr>
              ))}
              {tasks.length === 0 && (
                <tr>
                  <td colSpan={7} className="muted">
                    Нет задач по фильтрам
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      {selected && (
        <TaskDrawer
          taskId={selected}
          onClose={() => setSelected(null)}
          onChanged={() => void load()}
          mode="admin"
          departments={deps.map((d) => ({ id: d.id, code: d.code }))}
        />
      )}
    </section>
  )
}
