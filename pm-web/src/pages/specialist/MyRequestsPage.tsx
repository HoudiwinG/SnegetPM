import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import type { TaskDto } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { TaskDrawer } from '../../components/TaskDrawer'
import { taskStatusLabel } from '../../i18n/labels'

export function MyRequestsPage() {
  const { departments } = useAuth()
  const [tasks, setTasks] = useState<TaskDto[]>([])
  const [error, setError] = useState<string | null>(null)
  const [selected, setSelected] = useState<string | null>(null)

  const load = useCallback(async () => {
    const data = await api<TaskDto[]>('/api/me/requests')
    setTasks(data)
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  function statusLabel(t: TaskDto) {
    if (t.status === 'Rejected') return 'отклонена'
    if (t.assigneeId) return 'назначена'
    if (t.status === 'Backlog') return 'в бэклоге'
    return taskStatusLabel(t.status)
  }

  return (
    <section className="page-fill">
      <h1>Мои заявки</h1>
      <p className="lead">Исходящие заявки в отделы</p>
      {error && <p className="error">{error}</p>}
      <div className="page-fill-scroll">
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Заявка</th>
                <th>Отдел</th>
                <th>Статус</th>
                <th>Исполнитель</th>
              </tr>
            </thead>
            <tbody>
              {tasks.map((t) => (
                <tr key={t.id} className="clickable" onClick={() => setSelected(t.id)}>
                  <td>{t.title}</td>
                  <td>{t.departmentCode}</td>
                  <td>{statusLabel(t)}</td>
                  <td>{t.assigneeLogin ?? '—'}</td>
                </tr>
              ))}
              {tasks.length === 0 && (
                <tr>
                  <td colSpan={4} className="muted">
                    Заявок пока нет
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>
      <TaskDrawer
        taskId={selected}
        onClose={() => setSelected(null)}
        onChanged={() => void load()}
        mode="specialist"
        departments={departments}
      />
    </section>
  )
}
