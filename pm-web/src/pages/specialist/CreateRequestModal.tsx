import { useState, type FormEvent } from 'react'
import { api } from '../../api/client'
import type { DeptRef } from '../../api/types'

export function CreateRequestModal({
  departments,
  onClose,
  onCreated,
}: {
  departments: DeptRef[]
  onClose: () => void
  onCreated?: () => void
}) {
  const [departmentId, setDepartmentId] = useState(departments[0]?.id ?? '')
  const [title, setTitle] = useState('')
  const [purpose, setPurpose] = useState('')
  const [doneCriteria, setDoneCriteria] = useState('Выполнено по согласованию')
  const [priority, setPriority] = useState('P3')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function submit(e: FormEvent) {
    e.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await api('/api/tasks/department-request', {
        method: 'POST',
        body: JSON.stringify({ title, purpose, doneCriteria, departmentId, priority }),
      })
      onCreated?.()
      onClose()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <form className="modal" onClick={(e) => e.stopPropagation()} onSubmit={submit}>
        <h2>Заявка в отдел</h2>
        <p className="muted" style={{ margin: 0 }}>
          Заявка попадёт во входящие начальника отдела для разбора и назначения.
        </p>
        <label>
          Отдел
          <select value={departmentId} onChange={(e) => setDepartmentId(e.target.value)} required>
            {departments.map((d) => (
              <option key={d.id} value={d.id}>
                {d.code}
              </option>
            ))}
          </select>
        </label>
        <label>
          Заголовок
          <input value={title} onChange={(e) => setTitle(e.target.value)} required />
        </label>
        <label>
          Суть
          <textarea value={purpose} onChange={(e) => setPurpose(e.target.value)} required rows={3} />
        </label>
        <label>
          Критерий готовности
          <input value={doneCriteria} onChange={(e) => setDoneCriteria(e.target.value)} required />
        </label>
        <label>
          Приоритет
          <select value={priority} onChange={(e) => setPriority(e.target.value)}>
            {['P1', 'P2', 'P3', 'P4'].map((p) => (
              <option key={p} value={p}>
                {p}
              </option>
            ))}
          </select>
        </label>
        {error && <p className="error">{error}</p>}
        <div className="actions">
          <button type="button" className="ghost" onClick={onClose}>
            Отмена
          </button>
          <button type="submit" className="primary" disabled={busy}>
            Отправить
          </button>
        </div>
      </form>
    </div>
  )
}
