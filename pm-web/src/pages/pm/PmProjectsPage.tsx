import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, downloadAuthorized, uploadFile } from '../../api/client'
import type { ProjectDto } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import {
  pendingKindLabel,
  projectDeptStatusLabel,
  RAG_OPTIONS,
  ragLabel,
} from '../../i18n/labels'
import { activeProjectDepartments, CreateProjectTaskModal } from './CreateProjectTaskModal'

type DeptOpt = { id: string; code: string; name: string }
type TemplateOpt = { id: string; code: string; name: string; description?: string | null }

function toDateInput(value?: string | null): string {
  if (!value) return ''
  return value.slice(0, 10)
}

function formatBytes(n: number): string {
  if (n < 1024) return `${n} Б`
  if (n < 1024 * 1024) return `${(n / 1024).toFixed(1)} КБ`
  return `${(n / (1024 * 1024)).toFixed(1)} МБ`
}

export function PmProjectsPage() {
  const { isPm, isAdmin } = useAuth()
  const canAddProjectTasks = isPm || isAdmin
  const [projects, setProjects] = useState<ProjectDto[]>([])
  const [departments, setDepartments] = useState<DeptOpt[]>([])
  const [error, setError] = useState<string | null>(null)
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [startAt, setStartAt] = useState('')
  const [dueAt, setDueAt] = useState('')
  const [inviteDept, setInviteDept] = useState<Record<string, string>>({})
  const [taskProject, setTaskProject] = useState<ProjectDto | null>(null)
  const [templates, setTemplates] = useState<TemplateOpt[]>([])
  const [templateId, setTemplateId] = useState('')
  const [erpExternalId, setErpExternalId] = useState<Record<string, string>>({})
  const [erpMeta, setErpMeta] = useState<Record<string, string>>({})

  const load = useCallback(async () => {
    const [all, deps, tpl] = await Promise.all([
      api<ProjectDto[]>('/api/projects/'),
      api<DeptOpt[]>('/api/departments'),
      api<TemplateOpt[]>('/api/project-templates').catch(() => [] as TemplateOpt[]),
    ])
    setProjects(all)
    setDepartments(deps)
    setTemplates(tpl)
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  async function createProject() {
    if (!title.trim()) return
    try {
      await api('/api/projects/', {
        method: 'POST',
        body: JSON.stringify({
          title,
          description: description || null,
          startAt: startAt || null,
          dueAt: dueAt || null,
        }),
      })
      setTitle('')
      setDescription('')
      setStartAt('')
      setDueAt('')
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function createFromTemplate() {
    if (!templateId) return
    try {
      await api(`/api/projects/from-template/${templateId}`, {
        method: 'POST',
        body: JSON.stringify({
          title: title || null,
          description: description || null,
          startAt: startAt || null,
          dueAt: dueAt || null,
        }),
      })
      setTitle('')
      setDescription('')
      setStartAt('')
      setDueAt('')
      setTemplateId('')
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function saveErp(projectId: string) {
    try {
      await api(`/api/projects/${projectId}/meta`, {
        method: 'PATCH',
        body: JSON.stringify({
          externalId: erpExternalId[projectId] ?? null,
          erpMetadataJson: erpMeta[projectId] || null,
        }),
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function invite(projectId: string) {
    const departmentId = inviteDept[projectId]
    if (!departmentId) return
    try {
      await api(`/api/projects/${projectId}/invite`, {
        method: 'POST',
        body: JSON.stringify({ departmentId }),
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function approveJoin(projectId: string, departmentId: string) {
    try {
      await api(`/api/projects/${projectId}/departments/${departmentId}/approve-join`, {
        method: 'POST',
        body: '{}',
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function rejectJoin(projectId: string, departmentId: string) {
    try {
      await api(`/api/projects/${projectId}/departments/${departmentId}/reject-join`, {
        method: 'POST',
        body: '{}',
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function saveDates(projectId: string, start: string, due: string) {
    try {
      await api(`/api/projects/${projectId}/meta`, {
        method: 'PATCH',
        body: JSON.stringify({
          startAt: start || null,
          dueAt: due || null,
          clearStartAt: !start,
          clearDueAt: !due,
        }),
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function deleteProject(projectId: string, name: string) {
    if (!window.confirm(`Удалить проект «${name}»?`)) return
    try {
      await api(`/api/projects/${projectId}`, { method: 'DELETE' })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function uploadProjectFile(projectId: string, file: File) {
    try {
      await uploadFile(`/api/projects/${projectId}/files`, file)
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  async function removeFile(projectId: string, fileId: string, fileName: string) {
    if (!window.confirm(`Удалить файл «${fileName}»?`)) return
    try {
      await api(`/api/projects/${projectId}/files/${fileId}`, { method: 'DELETE' })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  return (
    <>
      <main className="content pad">
        <h1>Проекты</h1>
        <p className="lead">Создание, приглашения отделов и одобрение запросов на вступление</p>
        {error && <p className="error">{error}</p>}

        <section className="block panel">
          <h2>Новый проект</h2>
          <div className="inline-form">
            <input placeholder="Название" value={title} onChange={(e) => setTitle(e.target.value)} />
            <input
              placeholder="Описание"
              value={description}
              onChange={(e) => setDescription(e.target.value)}
            />
            <label className="field-inline">
              <span>Начало</span>
              <input type="date" value={startAt} onChange={(e) => setStartAt(e.target.value)} />
            </label>
            <label className="field-inline">
              <span>Срок</span>
              <input type="date" value={dueAt} onChange={(e) => setDueAt(e.target.value)} />
            </label>
            <button type="button" className="primary" disabled={!title.trim()} onClick={() => void createProject()}>
              Создать
            </button>
          </div>
          {templates.length > 0 && (
            <div className="inline-form" style={{ marginTop: '0.75rem' }}>
              <select value={templateId} onChange={(e) => setTemplateId(e.target.value)}>
                <option value="">Шаблон WBS…</option>
                {templates.map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.code} — {t.name}
                  </option>
                ))}
              </select>
              <button type="button" disabled={!templateId} onClick={() => void createFromTemplate()}>
                Создать из шаблона
              </button>
            </div>
          )}
        </section>

        <div className="card-list">
          {projects.map((p) => {
            const joinRequests = p.departments.filter(
              (d) => d.status === 'Invited' && d.pendingKind === 'JoinRequest',
            )
            return (
              <article key={p.id} className="project-card">
                <div className="project-card-main">
                  <div className="project-card-head">
                    <h3>{p.title}</h3>
                    <button
                      type="button"
                      className="danger"
                      onClick={() => void deleteProject(p.id, p.title)}
                    >
                      Удалить
                    </button>
                  </div>
                  <p className="muted">
                    RAG {ragLabel(p.ragStatus)}
                    {p.isWatched ? ' · в наблюдении' : ''}
                    {p.startAt || p.dueAt
                      ? ` · ${toDateInput(p.startAt) || '…'} — ${toDateInput(p.dueAt) || '…'}`
                      : ''}
                  </p>
                  <div className="inline-form">
                    <select
                      value={p.ragStatus}
                      onChange={(e) =>
                        void (async () => {
                          try {
                            await api(`/api/projects/${p.id}/meta`, {
                              method: 'PATCH',
                              body: JSON.stringify({ ragStatus: e.target.value }),
                            })
                            await load()
                          } catch (err) {
                            setError(err instanceof Error ? err.message : 'Ошибка')
                          }
                        })()
                      }
                    >
                      {RAG_OPTIONS.map((r) => (
                        <option key={r} value={r}>
                          {ragLabel(r)}
                        </option>
                      ))}
                    </select>
                    <label className="muted">
                      <input
                        type="checkbox"
                        checked={p.isWatched}
                        onChange={(e) =>
                          void (async () => {
                            try {
                              await api(`/api/projects/${p.id}/meta`, {
                                method: 'PATCH',
                                body: JSON.stringify({ isWatched: e.target.checked }),
                              })
                              await load()
                            } catch (err) {
                              setError(err instanceof Error ? err.message : 'Ошибка')
                            }
                          })()
                        }
                      />{' '}
                      в наблюдении
                    </label>
                  </div>

                  <div className="inline-form project-dates">
                    <label className="field-inline">
                      <span>ERP / ExternalId</span>
                      <input
                        placeholder="код заказа / ОКПД2"
                        value={erpExternalId[p.id] ?? ''}
                        onChange={(e) =>
                          setErpExternalId((m) => ({ ...m, [p.id]: e.target.value }))
                        }
                        onFocus={() => {
                          if (erpExternalId[p.id] !== undefined) return
                          void api<{ externalId?: string | null; erpMetadata?: unknown }>(
                            `/api/projects/${p.id}/erp-link`,
                          )
                            .then((link) => {
                              setErpExternalId((m) => ({
                                ...m,
                                [p.id]: link.externalId ?? '',
                              }))
                              setErpMeta((m) => ({
                                ...m,
                                [p.id]: link.erpMetadata
                                  ? JSON.stringify(link.erpMetadata)
                                  : '',
                              }))
                            })
                            .catch(() => undefined)
                        }}
                      />
                    </label>
                    <button type="button" onClick={() => void saveErp(p.id)}>
                      Сохранить ERP
                    </button>
                  </div>

                  <div className="inline-form project-dates">
                    <label className="field-inline">
                      <span>Начало</span>
                      <input
                        type="date"
                        defaultValue={toDateInput(p.startAt)}
                        key={`${p.id}-start-${toDateInput(p.startAt)}`}
                        onBlur={(e) => {
                          const nextStart = e.target.value
                          const nextDue = toDateInput(p.dueAt)
                          if (nextStart === toDateInput(p.startAt)) return
                          void saveDates(p.id, nextStart, nextDue)
                        }}
                      />
                    </label>
                    <label className="field-inline">
                      <span>Срок</span>
                      <input
                        type="date"
                        defaultValue={toDateInput(p.dueAt)}
                        key={`${p.id}-due-${toDateInput(p.dueAt)}`}
                        onBlur={(e) => {
                          const nextDue = e.target.value
                          const nextStart = toDateInput(p.startAt)
                          if (nextDue === toDateInput(p.dueAt)) return
                          void saveDates(p.id, nextStart, nextDue)
                        }}
                      />
                    </label>
                  </div>

                  <div className="project-files">
                    <div className="project-files-head">
                      <strong>Исходные файлы</strong>
                      <label className="file-upload">
                        <input
                          type="file"
                          onChange={(e) => {
                            const file = e.target.files?.[0]
                            e.target.value = ''
                            if (file) void uploadProjectFile(p.id, file)
                          }}
                        />
                        Загрузить
                      </label>
                    </div>
                    {(p.files?.length ?? 0) === 0 ? (
                      <p className="muted">Файлов пока нет</p>
                    ) : (
                      <ul className="plain-list file-list">
                        {(p.files ?? []).map((f) => (
                          <li key={f.id}>
                            <button
                              type="button"
                              className="linkish"
                              onClick={() =>
                                void downloadAuthorized(
                                  `/api/projects/${p.id}/files/${f.id}/download`,
                                  f.fileName,
                                ).catch((err: Error) => setError(err.message))
                              }
                            >
                              {f.fileName}
                            </button>
                            <span className="muted"> ({formatBytes(f.sizeBytes)})</span>
                            <button
                              type="button"
                              className="ghost danger-text"
                              onClick={() => void removeFile(p.id, f.id, f.fileName)}
                            >
                              удалить
                            </button>
                          </li>
                        ))}
                      </ul>
                    )}
                  </div>

                  <ul className="plain-list">
                    {p.departments.map((d) => (
                      <li key={d.departmentId}>
                        {d.code}: {projectDeptStatusLabel(d.status)}
                        {d.pendingKind ? ` (${pendingKindLabel(d.pendingKind)})` : ''}
                      </li>
                    ))}
                  </ul>
                </div>
                <div className="actions column">
                  {canAddProjectTasks && (
                    <button type="button" className="primary" onClick={() => setTaskProject(p)}>
                      Добавить задачу в план проекта
                    </button>
                  )}
                  <Link className="ghost" to={`/pm/plan?project=${p.id}`}>
                    Открыть график
                  </Link>
                  <div className="inline-form">
                    <select
                      value={inviteDept[p.id] ?? ''}
                      onChange={(e) => setInviteDept((m) => ({ ...m, [p.id]: e.target.value }))}
                    >
                      <option value="">Пригласить отдел</option>
                      {departments.map((d) => (
                        <option key={d.id} value={d.id}>
                          {d.code}
                        </option>
                      ))}
                    </select>
                    <button type="button" disabled={!inviteDept[p.id]} onClick={() => void invite(p.id)}>
                      Пригласить
                    </button>
                  </div>
                  {joinRequests.map((d) => (
                    <div key={d.departmentId} className="inline-form">
                      <span className="muted">Вступление {d.code}</span>
                      <button
                        type="button"
                        className="primary"
                        onClick={() => void approveJoin(p.id, d.departmentId)}
                      >
                        Одобрить
                      </button>
                      <button type="button" onClick={() => void rejectJoin(p.id, d.departmentId)}>
                        Отклонить
                      </button>
                    </div>
                  ))}
                </div>
              </article>
            )
          })}
        </div>
      </main>
      {taskProject && (
        <CreateProjectTaskModal
          projectId={taskProject.id}
          projectTitle={taskProject.title}
          departments={activeProjectDepartments(taskProject)}
          onClose={() => setTaskProject(null)}
          onCreated={() => void load()}
        />
      )}
    </>
  )
}
