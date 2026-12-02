import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import type { ProjectDto } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { projectDeptStatusLabel, ragLabel } from '../../i18n/labels'

export function HeadProjectsPage() {
  const { activeDepartmentId } = useAuth()
  const [projects, setProjects] = useState<ProjectDto[]>([])
  const [error, setError] = useState<string | null>(null)

  const load = useCallback(async () => {
    const all = await api<ProjectDto[]>('/api/projects/')
    setProjects(all)
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load, activeDepartmentId])

  async function accept(projectId: string) {
    if (!activeDepartmentId) return
    try {
      await api(`/api/projects/${projectId}/departments/${activeDepartmentId}/accept`, {
        method: 'POST',
        body: '{}',
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function rejectInvite(projectId: string) {
    if (!activeDepartmentId) return
    try {
      await api(`/api/projects/${projectId}/departments/${activeDepartmentId}/reject-invite`, {
        method: 'POST',
        body: '{}',
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function requestJoin(projectId: string) {
    if (!activeDepartmentId) return
    try {
      await api(`/api/projects/${projectId}/departments/${activeDepartmentId}/request-join`, {
        method: 'POST',
        body: '{}',
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  return (
    <section>
      <h1>Проекты</h1>
      <p className="lead">Приглашения, участие и запросы на вступление для отдела</p>
      {error && <p className="error">{error}</p>}
      <div className="card-list">
        {projects.map((p) => {
          const link = p.departments.find((d) => d.departmentId === activeDepartmentId)
          const pending = link?.pendingKind
          return (
            <article key={p.id} className="project-card">
              <div>
                <h3>{p.title}</h3>
                <p className="muted">
                  RAG {ragLabel(p.ragStatus)}
                  {p.startAt || p.dueAt
                    ? ` · ${(p.startAt ?? '').slice(0, 10) || '…'} — ${(p.dueAt ?? '').slice(0, 10) || '…'}`
                    : ''}
                  {link
                    ? ` · ${
                        link.status === 'Invited'
                          ? pending === 'JoinRequest'
                            ? 'ожидает РП (запрос на вступление)'
                            : 'приглашение'
                          : projectDeptStatusLabel(link.status)
                      }`
                    : ' · отдел не участник'}
                </p>
                <p className="muted">
                  Участники:{' '}
                  {p.departments
                    .filter((d) => d.status !== 'Left')
                    .map((d) => `${d.code}(${projectDeptStatusLabel(d.status)})`)
                    .join(', ') || '—'}
                </p>
                {(p.files?.length ?? 0) > 0 && (
                  <p className="muted">Файлы: {p.files.map((f) => f.fileName).join(', ')}</p>
                )}
              </div>
              <div className="actions">
                {link?.status === 'Invited' && pending === 'Invite' && (
                  <>
                    <button type="button" className="primary" onClick={() => void accept(p.id)}>
                      Принять приглашение
                    </button>
                    <button type="button" onClick={() => void rejectInvite(p.id)}>
                      Отклонить
                    </button>
                  </>
                )}
                {link?.status === 'Invited' && pending === 'JoinRequest' && (
                  <span className="muted">Запрос отправлен РП</span>
                )}
                {(!link || link.status === 'Left') && (
                  <button type="button" onClick={() => void requestJoin(p.id)}>
                    Запросить вступление
                  </button>
                )}
              </div>
            </article>
          )
        })}
        {projects.length === 0 && <p className="muted">Нет проектов</p>}
      </div>
    </section>
  )
}
