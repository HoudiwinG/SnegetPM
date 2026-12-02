import { useEffect, useState, type FormEvent } from 'react'
import { api } from '../../api/client'
import type { DeptRef } from '../../api/types'

type Props = {
  projectId: string
  projectTitle: string
  departments: DeptRef[]
  onClose: () => void
  onCreated?: () => void
}

export function CreateProjectTaskModal({
  projectId,
  projectTitle,
  departments,
  onClose,
  onCreated,
}: Props) {
  const [departmentId, setDepartmentId] = useState(departments[0]?.id ?? '')
  const [title, setTitle] = useState('')
  const [purpose, setPurpose] = useState('')
  const [doneCriteria, setDoneCriteria] = useState('')
  const [priority, setPriority] = useState('P3')
  const [dueAt, setDueAt] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (!departmentId && departments[0]) setDepartmentId(departments[0].id)
  }, [departmentId, departments])

  const canSubmit = departments.length > 0 && departmentId

  async function submit(e: FormEvent) {
    e.preventDefault()
    if (!canSubmit) return
    setBusy(true)
    setError(null)
    try {
      await api('/api/tasks/', {
        method: 'POST',
        body: JSON.stringify({
          title,
          purpose,
          doneCriteria,
          departmentId,
          priority,
          projectId,
          assigneeId: null,
          dueAt: dueAt ? new Date(dueAt).toISOString() : null,
        }),
      })
      window.dispatchEvent(new Event('pms:tasks-changed'))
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
        <h2>Задача в план проекта</h2>
        <p className="muted" style={{ margin: 0 }}>
          Проект: <strong>{projectTitle}</strong>
        </p>
        {departments.length === 0 ? (
          <p className="error">Нет активных отделов в проекте. Сначала пригласите отдел и дождитесь принятия.</p>
        ) : (
          <>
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
              Цель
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
            <label>
              Срок
              <input type="date" value={dueAt} onChange={(e) => setDueAt(e.target.value)} />
            </label>
          </>
        )}
        {error && <p className="error">{error}</p>}
        <div className="actions">
          <button type="button" className="ghost" onClick={onClose}>
            Отмена
          </button>
          <button type="submit" className="primary" disabled={busy || !canSubmit}>
            Добавить в план
          </button>
        </div>
      </form>
    </div>
  )
}

export function activeProjectDepartments(
  project: { departments: { departmentId: string; code: string; status: string }[] },
): DeptRef[] {
  return project.departments
    .filter((d) => d.status === 'Active')
    .map((d) => ({ id: d.departmentId, code: d.code }))
}
