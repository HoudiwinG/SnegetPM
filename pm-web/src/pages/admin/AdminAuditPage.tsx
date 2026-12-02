import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'

type AuditRow = {
  id: string
  action: string
  category: string
  summary: string
  actorUserId?: string | null
  actorLogin?: string | null
  occurredAt: string
}

export function AdminAuditPage() {
  const [rows, setRows] = useState<AuditRow[]>([])
  const [error, setError] = useState<string | null>(null)
  const [take, setTake] = useState(100)
  const [kind, setKind] = useState('')

  const load = useCallback(async () => {
    const data = await api<AuditRow[]>(`/api/admin/audit?take=${take}`)
    setRows(data)
  }, [take])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  const filtered = kind
    ? rows.filter(
        (r) =>
          r.action.toLowerCase().includes(kind.toLowerCase()) ||
          r.category.toLowerCase().includes(kind.toLowerCase()),
      )
    : rows

  return (
    <section className="page-fill">
      <h1>Аудит</h1>
      <div className="filters">
        <input
          placeholder="Фильтр по типу/категории"
          value={kind}
          onChange={(e) => setKind(e.target.value)}
        />
        <select value={take} onChange={(e) => setTake(Number(e.target.value))}>
          <option value={50}>50</option>
          <option value={100}>100</option>
          <option value={200}>200</option>
        </select>
        <button type="button" onClick={() => void load().catch((e: Error) => setError(e.message))}>
          Обновить
        </button>
      </div>
      {error && <p className="error">{error}</p>}
      <div className="page-fill-scroll">
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th>Время</th>
                <th>Тип</th>
                <th>Категория</th>
                <th>Описание</th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((r) => (
                <tr key={r.id}>
                  <td>{new Date(r.occurredAt).toLocaleString('ru-RU')}</td>
                  <td>{r.action}</td>
                  <td>{r.category}</td>
                  <td>
                    {r.summary}
                    {r.actorLogin ? ` (${r.actorLogin})` : ''}
                  </td>
                </tr>
              ))}
              {filtered.length === 0 && (
                <tr>
                  <td colSpan={4} className="muted">
                    Нет записей
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>
    </section>
  )
}
