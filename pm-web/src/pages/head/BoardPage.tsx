import { useCallback, useEffect, useMemo, useState } from 'react'
import { api } from '../../api/client'
import type { BoardTask } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { TaskCard } from '../../components/TaskCard'
import { TaskDrawer } from '../../components/TaskDrawer'

type BoardView = 'kanban' | 'list'
type BoardColumn = {
  key: string
  title: string
  tone: string
  emptyText: string
}

const DEPT_COLUMNS: BoardColumn[] = [
  { key: 'Backlog', title: 'Бэклог', tone: 'slate', emptyText: 'Нет задач в бэклоге' },
  { key: 'Doing', title: 'В работе', tone: 'blue', emptyText: 'Нет задач в работе' },
  { key: 'Review', title: 'На проверке', tone: 'green', emptyText: 'Нет задач на проверке' },
  { key: 'TransferPending', title: 'Пауза', tone: 'lime', emptyText: 'Нет задач на паузе' },
  { key: 'Blocked', title: 'Заблокирована', tone: 'coral', emptyText: 'Нет заблокированных задач' },
  { key: 'Overdue', title: 'Просроченный', tone: 'red', emptyText: 'Нет просроченных задач' },
]

function isOverdue(task: BoardTask): boolean {
  return Boolean(task.dueAt && new Date(task.dueAt) < new Date() && task.status !== 'Done')
}

export function BoardPage() {
  const { activeDepartmentId, departments } = useAuth()
  const [tasks, setTasks] = useState<BoardTask[]>([])
  const [error, setError] = useState<string | null>(null)
  const [selected, setSelected] = useState<string | null>(null)
  const [query, setQuery] = useState('')
  const [view, setView] = useState<BoardView>('kanban')
  const [hideDone, setHideDone] = useState(true)
  const [filterAssignee, setFilterAssignee] = useState('')
  const [filterPriority, setFilterPriority] = useState('')

  const load = useCallback(async () => {
    if (!activeDepartmentId) return
    const data = await api<{ tasks: BoardTask[] }>(`/api/departments/${activeDepartmentId}/board`)
    setTasks(data.tasks)
  }, [activeDepartmentId])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  useEffect(() => {
    const reload = () => void load().catch((e: Error) => setError(e.message))
    window.addEventListener('pms:tasks-changed', reload)
    return () => window.removeEventListener('pms:tasks-changed', reload)
  }, [load])

  const assignees = useMemo(
    () => [...new Set(tasks.map((t) => t.assigneeDisplayName || t.assignee).filter(Boolean))] as string[],
    [tasks],
  )

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase()
    return tasks.filter((t) => {
      if (hideDone && t.status === 'Done') return false
      if (filterPriority && t.priority !== filterPriority) return false
      if (filterAssignee) {
        const who = t.assigneeDisplayName || t.assignee
        if (who !== filterAssignee) return false
      }
      if (!q) return true
      const hay = [t.title, t.departmentCode, t.assigneeDisplayName, t.assignee, t.priority, t.workType]
        .filter(Boolean)
        .join(' ')
        .toLowerCase()
      return hay.includes(q)
    })
  }, [tasks, query, hideDone, filterAssignee, filterPriority])

  const columnTasks = useMemo(
    () =>
      DEPT_COLUMNS.map((column) => ({
        ...column,
        tasks:
          column.key === 'Overdue'
            ? filtered.filter(isOverdue)
            : filtered.filter((task) => task.status === column.key),
      })),
    [filtered],
  )

  function openCreate() {
    window.dispatchEvent(new Event('pms:open-create-task'))
  }

  return (
    <section className="myday-page">
      <div className="myday-toolbar">
        <div className="myday-toolbar-title">
          <h1>Доска отдела</h1>
          <p className="lead">Задачи отдела в том же виде, что и «Мой день»</p>
        </div>

        <div className="myday-toolbar-row">
          <label className="myday-search">
            <span className="myday-search-icon" aria-hidden>
              ⌕
            </span>
            <input
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Поиск по задачам, исполнителю"
            />
            {hideDone && (
              <button type="button" className="myday-filter-chip" onClick={() => setHideDone(false)}>
                Без готовых
                <span aria-hidden>×</span>
              </button>
            )}
          </label>

          <select value={filterAssignee} onChange={(e) => setFilterAssignee(e.target.value)}>
            <option value="">Исполнитель: все</option>
            {assignees.map((a) => (
              <option key={a} value={a}>
                {a}
              </option>
            ))}
          </select>
          <select value={filterPriority} onChange={(e) => setFilterPriority(e.target.value)}>
            <option value="">Приоритет: все</option>
            {['P1', 'P2', 'P3', 'P4'].map((p) => (
              <option key={p} value={p}>
                {p}
              </option>
            ))}
          </select>

          <div className="myday-view-switch" role="tablist" aria-label="Вид доски">
            <button
              type="button"
              role="tab"
              aria-selected={view === 'kanban'}
              className={view === 'kanban' ? 'active' : ''}
              onClick={() => setView('kanban')}
            >
              Канбан
            </button>
            <button
              type="button"
              role="tab"
              aria-selected={view === 'list'}
              className={view === 'list' ? 'active' : ''}
              onClick={() => setView('list')}
            >
              Список
            </button>
          </div>
        </div>
      </div>

      {error && <p className="error">{error}</p>}

      {view === 'kanban' ? (
        <div className="myday-board-scroll">
          <div className="myday-board">
            {columnTasks.map((column) => (
              <section key={column.key} className={`myday-column tone-${column.tone}`}>
                <header className="myday-stage">
                  <span className="myday-stage-title">
                    {column.title} ({column.tasks.length})
                  </span>
                  <button
                    type="button"
                    className="myday-stage-add"
                    aria-label="Создать задачу"
                    onClick={openCreate}
                  >
                    +
                  </button>
                </header>

                <div className="myday-column-list">
                  {column.tasks.length > 0 ? (
                    column.tasks.map((t) => (
                      <TaskCard
                        key={`${column.key}-${t.id}`}
                        task={t}
                        variant="board"
                        selected={selected === t.id}
                        onClick={() => setSelected(t.id)}
                      />
                    ))
                  ) : (
                    <div className="myday-empty">{column.emptyText}</div>
                  )}
                </div>
              </section>
            ))}
          </div>
        </div>
      ) : (
        <div className="myday-list">
          {filtered.length === 0 ? (
            <p className="muted">Нет задач по фильтру</p>
          ) : (
            filtered.map((t) => (
              <TaskCard
                key={t.id}
                task={t}
                variant="board"
                selected={selected === t.id}
                onClick={() => setSelected(t.id)}
              />
            ))
          )}
        </div>
      )}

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
