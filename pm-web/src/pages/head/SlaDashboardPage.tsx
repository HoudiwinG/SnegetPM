import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import { useAuth } from '../../auth/AuthContext'

type SlaBucket = {
  priority: string
  totalClosed: number
  onTimeClosed: number
  onTimePercent: number
  overdueOpen: number
  completedOvertime: number
}

type SlaDashboard = {
  departmentId?: string | null
  departmentCode?: string | null
  totalClosed: number
  onTimeClosed: number
  onTimePercent: number
  overdueOpen: number
  completedOvertime: number
  byPriority: SlaBucket[]
}

export function SlaDashboardPage() {
  const { activeDepartmentId } = useAuth()
  const [sla, setSla] = useState<SlaDashboard | null>(null)
  const [error, setError] = useState<string | null>(null)

  const load = useCallback(async () => {
    if (!activeDepartmentId) return
    setSla(await api<SlaDashboard>(`/api/reports/sla/departments/${activeDepartmentId}`))
  }, [activeDepartmentId])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  return (
    <section>
      <h1>SLA-дашборд</h1>
      <p className="lead">% в срок по закрытиям и сверхурочные завершения</p>
      {error && <p className="error">{error}</p>}
      {sla && (
        <>
          <div className="stats">
            <div>
              <span>% в срок</span>
              <strong>{sla.onTimePercent}%</strong>
            </div>
            <div>
              <span>Закрыто вовремя</span>
              <strong>
                {sla.onTimeClosed}/{sla.totalClosed}
              </strong>
            </div>
            <div>
              <span>Просрочено (открытые)</span>
              <strong>{sla.overdueOpen}</strong>
            </div>
            <div>
              <span>Сверхурочно</span>
              <strong>{sla.completedOvertime}</strong>
            </div>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Приоритет</th>
                  <th>Закрыто</th>
                  <th>В срок</th>
                  <th>% в срок</th>
                  <th>Просрочено (открытые)</th>
                  <th>Сверхурочно</th>
                </tr>
              </thead>
              <tbody>
                {sla.byPriority.map((b) => (
                  <tr key={b.priority}>
                    <td>{b.priority}</td>
                    <td>{b.totalClosed}</td>
                    <td>{b.onTimeClosed}</td>
                    <td>{b.onTimePercent}%</td>
                    <td>{b.overdueOpen}</td>
                    <td>{b.completedOvertime}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </section>
  )
}
