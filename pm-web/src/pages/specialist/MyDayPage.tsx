import { useCallback, useEffect, useMemo, useState } from 'react'
import { api } from '../../api/client'
import type { BoardTask } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { TaskCard } from '../../components/TaskCard'
import { TaskDrawer } from '../../components/TaskDrawer'

type MyDayTask = BoardTask & { department?: string }
type BoardView = 'kanban' | 'list'
type MyDayColumn = {
  key: string
  title: string
  tone: string
  emptyText: string
}

const MY_DAY_COLUMNS: MyDayColumn[] = [
  { key: 'Doing', title: 'В работе', tone: 'blue', emptyText: 'Нет задач в работе' },
  { key: 'Review', title: 'На проверке', tone: 'green', emptyText: 'Нет задач на проверке' },
  { key: 'TransferPending', title: 'Пауза', tone: 'lime', emptyText: 'Нет задач на паузе' },
  { key: 'Blocked', title: 'Заблокирована', tone: 'coral', emptyText: 'Нет заблокированных задач' },
  { key: 'Overdue', title: 'Просроченный', tone: 'red', emptyText: 'Нет просроченных задач' },
]

function isOverdue(task: MyDayTask): boolean {
  return Boolean(task.dueAt && new Date(task.dueAt) < new Date() && task.status !== 'Done')
}

export function MyDayPage() {
  const { departments } = useAuth()
  const [tasks, setTasks] = useState<MyDayTask[]>([])
  const [error, setError] = useState<string | null>(null)
  const [selected, setSelected] = useState<string | null>(null)
  const [query, setQuery] = useState('')
  const [view, setView] = useState<BoardView>('kanban')
  const [onlyActive, setOnlyActive] = useState(true)

  const load = useCallback(async () => {
    const data = await api<MyDayTask[]>('/api/me/my-day')
    setTasks(
      data
        .filter((t) => ['Doing', 'Blocked', 'TransferPending', 'Review'].includes(t.status))
        .map((t) => ({ ...t, departmentCode: t.departmentCode ?? t.department })),
    )
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase()
    return tasks.filter((t) => {
      if (onlyActive && !['Doing', 'Blocked', 'TransferPending', 'Review'].includes(t.status)) return false
      if (!q) return true
      const hay = [t.title, t.departmentCode, t.assigneeDisplayName, t.assignee, t.priority, t.workType]
        .filter(Boolean)
        .join(' ')
        .toLowerCase()
      return hay.includes(q)
    })
  }, [tasks, query, onlyActive])

  const columnTasks = useMemo(
    () =>
      MY_DAY_COLUMNS.map((column) => ({
        ...column,
        tasks:
          column.key === 'Overdue'
            ? filtered.filter(isOverdue)
            : filtered.filter((task) => task.status === column.key),
      })),
    [filtered],
  )

  return (
    <section className="myday-page">
      <div className="myday-toolbar">
        <div className="myday-toolbar-title">
          <h1>Мой день</h1>
          <p className="lead">Мои задачи во всех отделах совмещения</p>
        </div>

        <div className="myday-toolbar-row">
          <label className="myday-search">
            <span className="myday-search-icon" aria-hidden>
              ⌕
            </span>
            <input
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Поиск по задачам, отделу, исполнителю"
            />
            {onlyActive && (
              <button type="button" className="myday-filter-chip" onClick={() => setOnlyActive(false)}>
                В работе
                <span aria-hidden>×</span>
              </button>
            )}
          </label>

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
                  <span className="myday-stage-add" aria-hidden>
                    +
                  </span>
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
            <p className="muted">Нет активных задач</p>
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
        mode="specialist"
        departments={departments}
      />
    </section>
  )
}
