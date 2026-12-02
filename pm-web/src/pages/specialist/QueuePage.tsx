import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import type { BoardTask } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { TaskCard } from '../../components/TaskCard'
import { TaskDrawer } from '../../components/TaskDrawer'

export function QueuePage() {
  const { activeDepartmentId, departments } = useAuth()
  const [tasks, setTasks] = useState<BoardTask[]>([])
  const [error, setError] = useState<string | null>(null)
  const [selected, setSelected] = useState<string | null>(null)
  const [busyId, setBusyId] = useState<string | null>(null)

  const load = useCallback(async () => {
    if (!activeDepartmentId) return
    const data = await api<{ variant: string; tasks: BoardTask[] }>(
      `/api/departments/${activeDepartmentId}/board`,
    )
    setTasks(data.tasks.filter((t) => !t.assigneeId && (t.status === 'Backlog' || t.status === 'Rejected')))
  }, [activeDepartmentId])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  async function claim(id: string) {
    setBusyId(id)
    setError(null)
    try {
      await api(`/api/tasks/${id}/claim`, { method: 'POST', body: '{}' })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusyId(null)
    }
  }

  return (
    <section className="page-fill">
      <h1>Очередь отдела</h1>
      <p className="lead">Неназначенный бэклог (чужие задачи в работе скрыты)</p>
      {error && <p className="error">{error}</p>}
      <div className="page-fill-scroll">
        <div className="card-list">
          {tasks.map((t) => (
            <div key={t.id} className="task-card">
              <TaskCard task={t} onClick={() => setSelected(t.id)} selected={selected === t.id} />
              <div className="actions column">
                <button type="button" className="primary" disabled={busyId === t.id} onClick={() => void claim(t.id)}>
                  Взять в работу
                </button>
                <button type="button" className="ghost" onClick={() => setSelected(t.id)}>
                  Открыть
                </button>
              </div>
            </div>
          ))}
          {tasks.length === 0 && <p className="muted">Очередь пуста</p>}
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
