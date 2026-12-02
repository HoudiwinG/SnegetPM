import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import type { BoardTask, MemberDto } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { TaskDrawer } from '../../components/TaskDrawer'

export function InboxPage() {
  const { user, activeDepartmentId, departments } = useAuth()
  const [tasks, setTasks] = useState<BoardTask[]>([])
  const [members, setMembers] = useState<MemberDto[]>([])
  const [error, setError] = useState<string | null>(null)
  const [selected, setSelected] = useState<string | null>(null)
  const [assignMap, setAssignMap] = useState<Record<string, string>>({})
  const [rejectMap, setRejectMap] = useState<Record<string, string>>({})

  const load = useCallback(async () => {
    if (!activeDepartmentId) return
    const [board, mem] = await Promise.all([
      api<{ tasks: BoardTask[] }>(`/api/departments/${activeDepartmentId}/board`),
      api<MemberDto[]>(`/api/departments/${activeDepartmentId}/members`),
    ])
    setMembers(mem)
    setTasks(
      board.tasks.filter(
        (t) => t.source === 'DepartmentRequest' && !t.assigneeId && t.status === 'Backlog',
      ),
    )
  }, [activeDepartmentId])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  async function assign(taskId: string) {
    const assigneeId = assignMap[taskId]
    if (!assigneeId) return
    setError(null)
    try {
      await api(`/api/tasks/${taskId}/assign`, {
        method: 'POST',
        body: JSON.stringify({ assigneeId }),
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function reject(taskId: string) {
    const reviewComment = rejectMap[taskId]
    if (!reviewComment?.trim()) {
      setError('Укажите комментарий отклонения')
      return
    }
    try {
      await api(`/api/tasks/${taskId}/reject`, {
        method: 'POST',
        body: JSON.stringify({ reviewComment }),
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  return (
    <section className="page-fill">
      <h1>Входящие заявки</h1>
      <p className="lead">
        Ждут разбора: <strong>{tasks.length}</strong>
      </p>
      {error && <p className="error">{error}</p>}
      <div className="page-fill-scroll">
        <div className="card-list">
          {tasks.map((t) => (
            <article key={t.id} className="task-card">
              <div>
                <h3>{t.title}</h3>
                <p className="muted">{t.priority}</p>
                <p>{t.purpose}</p>
              </div>
              <div className="stack">
                <div className="inline-form">
                  <select
                    value={assignMap[t.id] ?? ''}
                    onChange={(e) => setAssignMap((m) => ({ ...m, [t.id]: e.target.value }))}
                  >
                    <option value="">Назначить…</option>
                    {user?.id && (
                      <option value={user.id}>На себя{user.displayName ? ` · ${user.displayName}` : ''}</option>
                    )}
                    {members
                      .filter((m) => m.userId !== user?.id)
                      .map((m) => (
                        <option key={m.userId} value={m.userId}>
                          {m.displayName} ({m.openTasks})
                        </option>
                      ))}
                  </select>
                  <button type="button" className="primary" onClick={() => void assign(t.id)}>
                    Назначить
                  </button>
                </div>
                <div className="inline-form">
                  <input
                    placeholder="Комментарий отклонения"
                    value={rejectMap[t.id] ?? ''}
                    onChange={(e) => setRejectMap((m) => ({ ...m, [t.id]: e.target.value }))}
                  />
                  <button type="button" onClick={() => void reject(t.id)}>
                    Отклонить
                  </button>
                </div>
                <button type="button" className="ghost" onClick={() => setSelected(t.id)}>
                  Открыть
                </button>
              </div>
            </article>
          ))}
          {tasks.length === 0 && <p className="muted">Входящих заявок нет</p>}
        </div>
      </div>
      <TaskDrawer
        taskId={selected}
        onClose={() => setSelected(null)}
        onChanged={() => void load()}
        mode="head"
        departments={departments}
      />
    </section>
  )
}
