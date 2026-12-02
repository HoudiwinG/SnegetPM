import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { api } from '../../api/client'
import type { DeptRef, MemberDto } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'

type AssignMode = 'me' | 'member' | 'backlog'

export function CreateTaskModal({
  departments,
  defaultDepartmentId,
  onClose,
  onCreated,
}: {
  departments: DeptRef[]
  defaultDepartmentId: string | null
  onClose: () => void
  onCreated?: () => void
}) {
  const { user } = useAuth()
  const [departmentId, setDepartmentId] = useState(defaultDepartmentId ?? departments[0]?.id ?? '')
  const [title, setTitle] = useState('')
  const [purpose, setPurpose] = useState('')
  const [doneCriteria, setDoneCriteria] = useState('')
  const [priority, setPriority] = useState('P3')
  const [assignMode, setAssignMode] = useState<AssignMode>('me')
  const [assigneeId, setAssigneeId] = useState('')
  const [members, setMembers] = useState<MemberDto[]>([])
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (!departmentId) return
    void api<MemberDto[]>(`/api/departments/${departmentId}/members`)
      .then(setMembers)
      .catch(() => setMembers([]))
  }, [departmentId])

  const otherMembers = useMemo(
    () => members.filter((m) => m.userId !== user?.id),
    [members, user?.id],
  )

  async function submit(e: FormEvent) {
    e.preventDefault()
    setBusy(true)
    setError(null)
    try {
      let nextAssignee: string | null = null
      if (assignMode === 'me') {
        if (!user?.id) throw new Error('Не удалось определить текущего пользователя')
        nextAssignee = user.id
      } else if (assignMode === 'member') {
        if (!assigneeId) throw new Error('Выберите сотрудника')
        nextAssignee = assigneeId
      }

      await api('/api/tasks/', {
        method: 'POST',
        body: JSON.stringify({
          title,
          purpose,
          doneCriteria,
          departmentId,
          priority,
          assigneeId: nextAssignee,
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
        <h2>Создать задачу</h2>
        <label>
          Отдел
          <select value={departmentId} onChange={(e) => setDepartmentId(e.target.value)}>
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

        <fieldset className="assign-fieldset">
          <legend>Кому выдать</legend>
          <label className="assign-option">
            <input
              type="radio"
              name="assignMode"
              checked={assignMode === 'me'}
              onChange={() => setAssignMode('me')}
            />
            На себя
            {user?.displayName ? <span className="muted"> · {user.displayName}</span> : null}
          </label>
          <label className="assign-option">
            <input
              type="radio"
              name="assignMode"
              checked={assignMode === 'member'}
              onChange={() => setAssignMode('member')}
            />
            Сотруднику отдела
          </label>
          {assignMode === 'member' && (
            <select
              value={assigneeId}
              onChange={(e) => setAssigneeId(e.target.value)}
              required={assignMode === 'member'}
            >
              <option value="">Выберите сотрудника…</option>
              {otherMembers.map((m) => (
                <option key={m.userId} value={m.userId}>
                  {m.displayName} ({m.openTasks} откр.)
                </option>
              ))}
            </select>
          )}
          <label className="assign-option">
            <input
              type="radio"
              name="assignMode"
              checked={assignMode === 'backlog'}
              onChange={() => setAssignMode('backlog')}
            />
            В бэклог отдела, без исполнителя
          </label>
        </fieldset>

        {error && <p className="error">{error}</p>}
        <div className="actions">
          <button type="button" className="ghost" onClick={onClose}>
            Отмена
          </button>
          <button type="submit" className="primary" disabled={busy}>
            Создать
          </button>
        </div>
      </form>
    </div>
  )
}
