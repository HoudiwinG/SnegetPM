import { useCallback, useEffect, useState } from 'react'
import { api, downloadAuthorized } from '../../api/client'
import type { DepartmentReport } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'

export function ReportPage() {
  const { activeDepartmentId } = useAuth()
  const [report, setReport] = useState<DepartmentReport | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const load = useCallback(async () => {
    if (!activeDepartmentId) return
    setReport(await api<DepartmentReport>(`/api/reports/departments/${activeDepartmentId}`))
  }, [activeDepartmentId])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  async function exportReport(format: 'xlsx' | 'pdf') {
    if (!activeDepartmentId) return
    setBusy(true)
    setError(null)
    try {
      await downloadAuthorized(
        `/api/reports/departments/${activeDepartmentId}/export?format=${format}`,
        `report.${format}`,
      )
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка экспорта')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section>
      <h1>Отчёт отдела</h1>
      <div className="actions">
        <button type="button" disabled={busy || !activeDepartmentId} onClick={() => void exportReport('xlsx')}>
          Excel
        </button>
        <button type="button" disabled={busy || !activeDepartmentId} onClick={() => void exportReport('pdf')}>
          PDF
        </button>
      </div>
      {error && <p className="error">{error}</p>}
      {report && (
        <div className="stats">
          <div>
            <span>Всего</span>
            <strong>{report.total}</strong>
          </div>
          <div>
            <span>Бэклог</span>
            <strong>{report.backlog}</strong>
          </div>
          <div>
            <span>В работе</span>
            <strong>{report.doing}</strong>
          </div>
          <div>
            <span>Готово</span>
            <strong>{report.done}</strong>
          </div>
          <div>
            <span>Просрочено</span>
            <strong>{report.overdue}</strong>
          </div>
          <div>
            <span>Сверхурочно</span>
            <strong>{report.completedOvertime}</strong>
          </div>
          <div>
            <span>% готово</span>
            <strong>{report.donePercent}%</strong>
          </div>
        </div>
      )}
    </section>
  )
}
