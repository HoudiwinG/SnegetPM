import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import { useAuth } from '../../auth/AuthContext'

type DayLoad = { date: string; openTaskCount: number }
type AssigneeLoad = {
  userId: string
  login: string
  displayName: string
  days: DayLoad[]
}
type ResourceLoad = {
  departmentId: string
  from: string
  to: string
  assignees: AssigneeLoad[]
}

export function ResourceLoadPage() {
  const { activeDepartmentId } = useAuth()
  const [data, setData] = useState<ResourceLoad | null>(null)
  const [error, setError] = useState<string | null>(null)

  const load = useCallback(async () => {
    if (!activeDepartmentId) return
    const from = new Date()
    from.setDate(from.getDate() - 3)
    const to = new Date()
    to.setDate(to.getDate() + 14)
    const qs = new URLSearchParams({
      from: from.toISOString().slice(0, 10),
      to: to.toISOString().slice(0, 10),
    })
    setData(await api<ResourceLoad>(`/api/departments/${activeDepartmentId}/resource-load?${qs}`))
  }, [activeDepartmentId])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  return (
    <section className="content pad">
      <h1>Нагрузка отдела</h1>
      <p className="lead">Открытые задачи по исполнителям на шкале времени</p>
      {error && <p className="error">{error}</p>}
      {!data && !error && <p className="muted">Загрузка…</p>}
      {data && data.assignees.length === 0 && <p className="muted">Нет назначенных открытых задач</p>}
      {data && data.assignees.length > 0 && (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Исполнитель</th>
                {data.assignees[0]?.days.map((d) => (
                  <th key={d.date}>{new Date(d.date).toLocaleDateString('ru-RU', { day: '2-digit', month: '2-digit' })}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {data.assignees.map((a) => (
                <tr key={a.userId}>
                  <td>
                    <strong>{a.displayName}</strong>
                    <div className="muted">{a.login}</div>
                  </td>
                  {a.days.map((d) => (
                    <td
                      key={d.date}
                      style={{
                        background:
                          d.openTaskCount >= 4
                            ? 'rgba(220,80,80,0.35)'
                            : d.openTaskCount >= 2
                              ? 'rgba(220,180,60,0.3)'
                              : d.openTaskCount > 0
                                ? 'rgba(80,160,100,0.25)'
                                : undefined,
                        textAlign: 'center',
                      }}
                    >
                      {d.openTaskCount || '·'}
                    </td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
