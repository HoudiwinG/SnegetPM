import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'

type Pulse = {
  overdueByPriority: { priority: string; count: number }[]
  wipOverflow: {
    departmentId: string
    departmentCode: string
    userId: string
    login: string
    openTasks: number
    wipLimit: number
  }[]
  staleTransfers: {
    taskId: string
    title: string
    departmentId: string
    departmentCode: string
    pendingSince: string
    ageDays: number
  }[]
  departmentsWithoutHead: { departmentId: string; code: string; name: string }[]
}

export function DirectorPulsePage() {
  const [pulse, setPulse] = useState<Pulse | null>(null)
  const [error, setError] = useState<string | null>(null)

  const load = useCallback(async () => {
    setPulse(await api<Pulse>('/api/reports/pulse'))
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  return (
    <section className="content pad">
      <h1>Узкие места</h1>
      <p className="lead">Просрочки, перегруз WIP, зависшие перенаправления, отделы без начальника</p>
      {error && <p className="error">{error}</p>}
      {!pulse && !error && <p className="muted">Загрузка…</p>}
      {pulse && (
        <div className="stats" style={{ display: 'grid', gap: '1.25rem' }}>
          <div>
            <h2>Просрочки по приоритету</h2>
            <ul className="plain-list">
              {pulse.overdueByPriority.map((p) => (
                <li key={p.priority}>
                  {p.priority}: <strong>{p.count}</strong>
                </li>
              ))}
              {pulse.overdueByPriority.length === 0 && <li className="muted">Нет</li>}
            </ul>
          </div>
          <div>
            <h2>WIP overflow</h2>
            <ul className="plain-list">
              {pulse.wipOverflow.map((w) => (
                <li key={`${w.departmentId}-${w.userId}`}>
                  {w.departmentCode} / {w.login}: {w.openTasks} / лимит {w.wipLimit}
                </li>
              ))}
              {pulse.wipOverflow.length === 0 && <li className="muted">Нет перегрузок</li>}
            </ul>
          </div>
          <div>
            <h2>Зависшие перенаправления (&gt;3 дн.)</h2>
            <ul className="plain-list">
              {pulse.staleTransfers.map((t) => (
                <li key={t.taskId}>
                  {t.departmentCode}: {t.title} ({t.ageDays} дн.)
                </li>
              ))}
              {pulse.staleTransfers.length === 0 && <li className="muted">Нет</li>}
            </ul>
          </div>
          <div>
            <h2>Отделы без начальника</h2>
            <ul className="plain-list">
              {pulse.departmentsWithoutHead.map((d) => (
                <li key={d.departmentId}>
                  {d.code} — {d.name}
                </li>
              ))}
              {pulse.departmentsWithoutHead.length === 0 && <li className="muted">Все отделы покрыты</li>}
            </ul>
          </div>
        </div>
      )}
    </section>
  )
}
