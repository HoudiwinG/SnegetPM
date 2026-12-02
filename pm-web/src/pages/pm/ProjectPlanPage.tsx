import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api } from '../../api/client'
import type { ProjectDto } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { TaskDrawer } from '../../components/TaskDrawer'
import { taskStatusLabel } from '../../i18n/labels'

type PlanTask = {
  id: string
  parentTaskId?: string | null
  wbs: string
  title: string
  status: string
  priority: string
  start: string
  end: string
  durationDays: number
  assigneeLogin?: string | null
  assigneeDisplayName?: string | null
  depth: number
}

type PlanDto = {
  projectId: string
  title: string
  rangeStart?: string | null
  rangeEnd?: string | null
  tasks: PlanTask[]
  dependencies: PlanDependency[]
}

type PlanDependency = {
  id: string
  predecessorTaskId: string
  successorTaskId: string
  type: string
  lagDays: number
}

function monthLabel(d: Date): string {
  return d.toLocaleDateString('ru-RU', { month: 'short', year: 'numeric' })
}

function startOfMonth(d: Date): Date {
  return new Date(d.getFullYear(), d.getMonth(), 1)
}

function addMonths(d: Date, n: number): Date {
  return new Date(d.getFullYear(), d.getMonth() + n, 1)
}

function daysBetween(a: Date, b: Date): number {
  return Math.round((b.getTime() - a.getTime()) / 86400000)
}

const TABLE_WIDTH_KEY = 'sneget_pms_gantt_table_width'
const TABLE_WIDTH_MIN = 280
const TABLE_WIDTH_MAX = 900
const TABLE_WIDTH_DEFAULT = 420

function readStoredTableWidth(): number {
  try {
    const raw = localStorage.getItem(TABLE_WIDTH_KEY)
    const n = raw ? Number(raw) : NaN
    if (Number.isFinite(n) && n >= TABLE_WIDTH_MIN && n <= TABLE_WIDTH_MAX) return n
  } catch {
    /* ignore */
  }
  return TABLE_WIDTH_DEFAULT
}

export function ProjectPlanPage() {
  const { isHead, isPm, isDirector } = useAuth()
  const [depPred, setDepPred] = useState('')
  const [depSucc, setDepSucc] = useState('')
  const [depType, setDepType] = useState('FinishToStart')
  const [searchParams] = useSearchParams()
  const [projects, setProjects] = useState<ProjectDto[]>([])
  const [projectId, setProjectId] = useState('')
  const [plan, setPlan] = useState<PlanDto | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [collapsed, setCollapsed] = useState<Set<string>>(new Set())
  const [selectedTaskId, setSelectedTaskId] = useState<string | null>(null)
  const [chartAreaWidth, setChartAreaWidth] = useState(0)
  const [tableWidth, setTableWidth] = useState(readStoredTableWidth)
  const [resizing, setResizing] = useState(false)
  const chartRef = useRef<HTMLDivElement>(null)
  const tableRef = useRef<HTMLDivElement>(null)
  const shellRef = useRef<HTMLDivElement>(null)
  const dragRef = useRef<{ startX: number; startWidth: number } | null>(null)
  const scrollLock = useRef(false)

  const loadProjects = useCallback(async () => {
    const list = await api<ProjectDto[]>('/api/projects/')
    setProjects(list)
    if (!projectId && list.length > 0) setProjectId(list[0].id)
  }, [projectId])

  const loadPlan = useCallback(async (id: string) => {
    const data = await api<PlanDto>(`/api/projects/${id}/plan`)
    setPlan({ ...data, dependencies: data.dependencies ?? [] })
  }, [])

  useEffect(() => {
    void loadProjects().catch((e: Error) => setError(e.message))
  }, [loadProjects])

  useEffect(() => {
    const fromQuery = searchParams.get('project')
    if (fromQuery) setProjectId(fromQuery)
  }, [searchParams])

  useEffect(() => {
    if (!projectId) {
      setPlan(null)
      setSelectedTaskId(null)
      return
    }
    void loadPlan(projectId).catch((e: Error) => setError(e.message))
  }, [projectId, loadPlan])

  useEffect(() => {
    const el = chartRef.current
    if (!el) return
    const sync = () => setChartAreaWidth(el.clientWidth)
    sync()
    const ro = new ResizeObserver(sync)
    ro.observe(el)
    return () => ro.disconnect()
  }, [plan, tableWidth])

  function syncVerticalScroll(source: 'table' | 'chart') {
    const table = tableRef.current
    const chart = chartRef.current
    if (!table || !chart || scrollLock.current) return
    scrollLock.current = true
    if (source === 'table') chart.scrollTop = table.scrollTop
    else table.scrollTop = chart.scrollTop
    requestAnimationFrame(() => {
      scrollLock.current = false
    })
  }

  useEffect(() => {
    if (!resizing) return

    function onMove(e: PointerEvent) {
      const drag = dragRef.current
      if (!drag) return
      const shellW = shellRef.current?.clientWidth ?? 1200
      const maxForShell = Math.max(TABLE_WIDTH_MIN, shellW - 240)
      const next = Math.min(
        Math.max(drag.startWidth + (e.clientX - drag.startX), TABLE_WIDTH_MIN),
        Math.min(TABLE_WIDTH_MAX, maxForShell),
      )
      setTableWidth(next)
    }

    function onUp() {
      dragRef.current = null
      setResizing(false)
      setTableWidth((w) => {
        try {
          localStorage.setItem(TABLE_WIDTH_KEY, String(Math.round(w)))
        } catch {
          /* ignore */
        }
        return w
      })
    }

    window.addEventListener('pointermove', onMove)
    window.addEventListener('pointerup', onUp)
    window.addEventListener('pointercancel', onUp)
    document.body.style.cursor = 'col-resize'
    document.body.style.userSelect = 'none'
    return () => {
      window.removeEventListener('pointermove', onMove)
      window.removeEventListener('pointerup', onUp)
      window.removeEventListener('pointercancel', onUp)
      document.body.style.cursor = ''
      document.body.style.userSelect = ''
    }
  }, [resizing])

  const childrenByParent = useMemo(() => {
    const map = new Map<string, string[]>()
    for (const t of plan?.tasks ?? []) {
      if (!t.parentTaskId) continue
      const list = map.get(t.parentTaskId) ?? []
      list.push(t.id)
      map.set(t.parentTaskId, list)
    }
    return map
  }, [plan])

  const visibleTasks = useMemo(() => {
    const tasks = plan?.tasks ?? []
    const byId = new Map(tasks.map((t) => [t.id, t]))
    return tasks.filter((t) => {
      let parentId = t.parentTaskId ?? null
      while (parentId) {
        if (collapsed.has(parentId)) return false
        parentId = byId.get(parentId)?.parentTaskId ?? null
      }
      return true
    })
  }, [plan, collapsed])

  const { months, rangeStart, totalDays, todayOffset } = useMemo(() => {
    if (!plan?.rangeStart || !plan.rangeEnd) {
      return { months: [] as { label: string; days: number }[], rangeStart: new Date(), totalDays: 30, todayOffset: 0 }
    }
    const start = startOfMonth(new Date(plan.rangeStart))
    const endExclusive = addMonths(startOfMonth(new Date(plan.rangeEnd)), 1)
    const months: { label: string; days: number }[] = []
    let cur = start
    while (cur < endExclusive) {
      const next = addMonths(cur, 1)
      months.push({ label: monthLabel(cur), days: Math.max(daysBetween(cur, next), 1) })
      cur = next
      if (months.length > 24) break
    }
    const today = new Date()
    today.setHours(0, 0, 0, 0)
    return {
      months,
      rangeStart: start,
      totalDays: Math.max(months.reduce((s, m) => s + m.days, 0), 1),
      todayOffset: daysBetween(start, today),
    }
  }, [plan])

  const pxPerDay = 8
  const minWidth = totalDays * pxPerDay
  const chartWidth = Math.max(minWidth, chartAreaWidth)
  const extraPx = Math.max(0, chartWidth - minWidth)
  const monthColumns = months
    .map((m, i) => `${m.days * pxPerDay + (i === months.length - 1 ? extraPx : 0)}px`)
    .join(' ')

  const rowIndexById = useMemo(() => {
    const map = new Map<string, number>()
    visibleTasks.forEach((t, i) => map.set(t.id, i))
    return map
  }, [visibleTasks])

  async function addDependency() {
    if (!projectId || !depPred || !depSucc) return
    setError(null)
    try {
      await api(`/api/projects/${projectId}/dependencies`, {
        method: 'POST',
        body: JSON.stringify({
          predecessorTaskId: depPred,
          successorTaskId: depSucc,
          type: depType,
          lagDays: 0,
        }),
      })
      setDepPred('')
      setDepSucc('')
      await loadPlan(projectId)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  const dependencyLines = useMemo(() => {
    if (!plan?.dependencies?.length) return []
    const rowH = 36
    const headH = 32
    return plan.dependencies
      .map((d) => {
        const pred = plan.tasks.find((t) => t.id === d.predecessorTaskId)
        const succ = plan.tasks.find((t) => t.id === d.successorTaskId)
        const predRow = rowIndexById.get(d.predecessorTaskId)
        const succRow = rowIndexById.get(d.successorTaskId)
        if (!pred || !succ || predRow === undefined || succRow === undefined) return null
        const predAnchor =
          d.type === 'StartToStart'
            ? daysBetween(rangeStart, new Date(pred.start)) * pxPerDay
            : daysBetween(rangeStart, new Date(pred.end)) * pxPerDay + pxPerDay
        const succX = daysBetween(rangeStart, new Date(succ.start)) * pxPerDay
        const y1 = headH + predRow * rowH + rowH / 2
        const y2 = headH + succRow * rowH + rowH / 2
        return { id: d.id, x1: predAnchor, y1, x2: succX, y2 }
      })
      .filter(Boolean) as { id: string; x1: number; y1: number; x2: number; y2: number }[]
  }, [plan, rowIndexById, rangeStart, pxPerDay])

  function toggleCollapse(id: string) {
    setCollapsed((prev) => {
      const next = new Set(prev)
      if (next.has(id)) next.delete(id)
      else next.add(id)
      return next
    })
  }

  return (
    <>
      <main className="content pad gantt-page">
        <h1>План проекта</h1>
        <p className="lead">Диаграмма Ганта по задачам выбранного проекта</p>
        {error && <p className="error">{error}</p>}

        <div className="filters">
          <select value={projectId} onChange={(e) => setProjectId(e.target.value)}>
            <option value="">Проект…</option>
            {projects.map((p) => (
              <option key={p.id} value={p.id}>
                {p.title}
              </option>
            ))}
          </select>
        </div>

        {!plan && <p className="muted">Выберите проект</p>}
        {plan && plan.tasks.length === 0 && (
          <p className="muted">В проекте «{plan.title}» пока нет задач</p>
        )}

        {plan && plan.tasks.length > 0 && (
          <>
            <h2 style={{ marginTop: '1rem' }}>План проекта «{plan.title}»</h2>
            {isPm && (
              <div className="filters inline-form" style={{ marginBottom: '0.75rem' }}>
                <select value={depPred} onChange={(e) => setDepPred(e.target.value)}>
                  <option value="">Предшественник…</option>
                  {plan.tasks.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.wbs} — {t.title}
                    </option>
                  ))}
                </select>
                <select value={depSucc} onChange={(e) => setDepSucc(e.target.value)}>
                  <option value="">Последователь…</option>
                  {plan.tasks.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.wbs} — {t.title}
                    </option>
                  ))}
                </select>
                <select value={depType} onChange={(e) => setDepType(e.target.value)}>
                  <option value="FinishToStart">FS</option>
                  <option value="StartToStart">SS</option>
                </select>
                <button type="button" disabled={!depPred || !depSucc} onClick={() => void addDependency()}>
                  Добавить зависимость
                </button>
              </div>
            )}
            <div
              className={`gantt-shell${resizing ? ' resizing' : ''}`}
              ref={shellRef}
              style={{ gridTemplateColumns: `${tableWidth}px 6px 1fr` }}
            >
              <div
                className="gantt-table"
                ref={tableRef}
                onScroll={() => syncVerticalScroll('table')}
              >
                <table>
                  <thead>
                    <tr>
                      <th>ИСР</th>
                      <th>Название</th>
                      <th>Начало</th>
                      <th>Окончание</th>
                      <th>Дней</th>
                    </tr>
                  </thead>
                  <tbody>
                    {visibleTasks.map((t) => {
                      const hasChildren = (childrenByParent.get(t.id)?.length ?? 0) > 0
                      const isCollapsed = collapsed.has(t.id)
                      return (
                        <tr key={t.id} className={selectedTaskId === t.id ? 'gantt-row-selected' : undefined}>
                          <td>
                            {hasChildren ? (
                              <button
                                type="button"
                                className="gantt-toggle"
                                aria-label={isCollapsed ? 'Развернуть' : 'Свернуть'}
                                onClick={() => toggleCollapse(t.id)}
                              >
                                {isCollapsed ? '▶' : '▼'}
                              </button>
                            ) : (
                              <span className="gantt-toggle-spacer" />
                            )}
                            {t.wbs}
                          </td>
                          <td className="gantt-name" style={{ paddingLeft: `${0.55 + t.depth * 0.7}rem` }}>
                            <div className="gantt-name-inner">
                              <button type="button" className="gantt-title-btn" onClick={() => setSelectedTaskId(t.id)}>
                                {t.title}
                              </button>
                              <div className="muted" style={{ fontSize: '0.75rem' }}>
                                {taskStatusLabel(t.status)}
                                {t.assigneeDisplayName || t.assigneeLogin
                                  ? ` · ${t.assigneeDisplayName || t.assigneeLogin}`
                                  : ''}
                              </div>
                            </div>
                          </td>
                          <td>{new Date(t.start).toLocaleDateString('ru-RU')}</td>
                          <td>{new Date(t.end).toLocaleDateString('ru-RU')}</td>
                          <td>{t.durationDays}</td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>

              <div
                className="gantt-splitter"
                role="separator"
                aria-orientation="vertical"
                aria-label="Изменить ширину таблицы"
                aria-valuenow={Math.round(tableWidth)}
                aria-valuemin={TABLE_WIDTH_MIN}
                aria-valuemax={TABLE_WIDTH_MAX}
                onPointerDown={(e) => {
                  e.preventDefault()
                  dragRef.current = { startX: e.clientX, startWidth: tableWidth }
                  setResizing(true)
                }}
              />

              <div
                className="gantt-chart"
                ref={chartRef}
                onScroll={() => syncVerticalScroll('chart')}
              >
                <div className="gantt-months" style={{ width: chartWidth, gridTemplateColumns: monthColumns }}>
                  {months.map((m) => (
                    <div key={m.label + m.days} className="gantt-month">
                      {m.label}
                    </div>
                  ))}
                </div>
                <div className="gantt-rows" style={{ width: chartWidth, position: 'relative' }}>
                  <svg
                    className="gantt-deps"
                    width={chartWidth}
                    height={visibleTasks.length * 36 + 32}
                    style={{ position: 'absolute', left: 0, top: 0, pointerEvents: 'none' }}
                  >
                    {dependencyLines.map((l) => (
                      <path
                        key={l.id}
                        d={`M ${l.x1} ${l.y1} L ${l.x1 + 12} ${l.y1} L ${l.x1 + 12} ${l.y2} L ${l.x2} ${l.y2}`}
                        fill="none"
                        stroke="var(--accent, #4a7fd4)"
                        strokeWidth={1.5}
                        markerEnd="url(#gantt-arrow)"
                      />
                    ))}
                    <defs>
                      <marker id="gantt-arrow" markerWidth="6" markerHeight="6" refX="5" refY="3" orient="auto">
                        <path d="M0,0 L6,3 L0,6 Z" fill="var(--accent, #4a7fd4)" />
                      </marker>
                    </defs>
                  </svg>
                  {todayOffset >= 0 && todayOffset <= totalDays && (
                    <div className="gantt-today" style={{ left: todayOffset * pxPerDay }}>
                      <span className="gantt-today-label">Сегодня</span>
                    </div>
                  )}
                  {visibleTasks.map((t) => {
                    const left = daysBetween(rangeStart, new Date(t.start)) * pxPerDay
                    const width = Math.max(t.durationDays * pxPerDay, 10)
                    const cls =
                      t.status === 'Done'
                        ? 'gantt-bar done'
                        : t.status === 'Review'
                          ? 'gantt-bar review'
                          : 'gantt-bar'
                    return (
                      <div
                        key={t.id}
                        className={`gantt-row${selectedTaskId === t.id ? ' gantt-row-selected' : ''}`}
                      >
                        <button
                          type="button"
                          className={cls}
                          style={{ left, width }}
                          title={t.title}
                          onClick={() => setSelectedTaskId(t.id)}
                        >
                          {t.assigneeDisplayName || t.assigneeLogin || ''}
                        </button>
                      </div>
                    )
                  })}
                </div>
              </div>
            </div>
          </>
        )}
      </main>

      <TaskDrawer
        taskId={selectedTaskId}
        onClose={() => setSelectedTaskId(null)}
        onChanged={() => {
          if (projectId) void loadPlan(projectId).catch((e: Error) => setError(e.message))
        }}
        mode={isDirector ? 'readonly' : isPm ? 'project' : isHead ? 'head' : 'specialist'}
      />
    </>
  )
}
