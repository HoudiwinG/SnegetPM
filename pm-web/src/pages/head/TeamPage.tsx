import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import type { MemberDto } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { roleLabel } from '../../i18n/labels'

export function TeamPage() {
  const { activeDepartmentId } = useAuth()
  const [members, setMembers] = useState<MemberDto[]>([])
  const [error, setError] = useState<string | null>(null)

  const load = useCallback(async () => {
    if (!activeDepartmentId) return
    setMembers(await api<MemberDto[]>(`/api/departments/${activeDepartmentId}/members`))
  }, [activeDepartmentId])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  return (
    <section>
      <h1>Команда</h1>
      <p className="lead">Специалисты и загрузка (открытые задачи)</p>
      {error && <p className="error">{error}</p>}
      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Сотрудник</th>
              <th>Логин</th>
              <th>Роли в отделе</th>
              <th>Открытых задач</th>
              <th>Загрузка</th>
            </tr>
          </thead>
          <tbody>
            {members.map((m) => (
              <tr key={m.userId}>
                <td>{m.displayName}</td>
                <td>{m.login}</td>
                <td>{m.roles.map((r) => roleLabel(r)).join(', ') || '—'}</td>
                <td>{m.openTasks}</td>
                <td>
                  {m.openTasks}/{m.wipLimit ?? 8}
                  {(m.wipLimit ?? 8) > 0 && m.openTasks >= (m.wipLimit ?? 8) ? ' ⚠' : ''}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  )
}
