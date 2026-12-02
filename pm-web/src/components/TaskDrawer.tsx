import { useEffect, useState } from 'react'
import { api, downloadArtifact, uploadFile } from '../api/client'
import type { CommentDto, TaskDto, TimelineItem } from '../api/types'
import { eventTypeLabel, taskStatusLabel } from '../i18n/labels'

export type TaskDrawerMode = 'specialist' | 'head' | 'project' | 'readonly' | 'admin'

type Props = {
  taskId: string | null
  onClose: () => void
  onChanged?: () => void
  mode: TaskDrawerMode
  departments?: { id: string; code: string }[]
}

const MAX_UPLOAD_MB = 20

function allowMutate(task: TaskDto, mode: TaskDrawerMode): boolean {
  if (mode === 'readonly' || mode === 'project') return false
  return task.canMutate
}

function allowTransfer(task: TaskDto, mode: TaskDrawerMode): boolean {
  if (mode === 'readonly' || mode === 'project') return false
  return task.canTransfer
}

function allowSubtask(task: TaskDto, mode: TaskDrawerMode): boolean {
  if (mode === 'readonly' || mode === 'project') return false
  return task.canAddSubtask
}

function allowArtifactUpload(task: TaskDto, mode: TaskDrawerMode): boolean {
  return allowMutate(task, mode) && task.status !== 'Done' && task.status !== 'Rejected'
}

const MODE_LABELS: Record<TaskDrawerMode, string | null> = {
  specialist: null,
  head: 'Режим начальника',
  project: 'Режим проекта (только просмотр исполнения)',
  readonly: 'Только просмотр',
  admin: 'Режим администратора',
}

export function TaskDrawer({ taskId, onClose, onChanged, mode, departments = [] }: Props) {
  const [stack, setStack] = useState<string[]>([])
  const currentId = stack[stack.length - 1] ?? null
  const [task, setTask] = useState<TaskDto | null>(null)
  const [subtasks, setSubtasks] = useState<TaskDto[]>([])
  const [timeline, setTimeline] = useState<TimelineItem[]>([])
  const [comments, setComments] = useState<CommentDto[]>([])
  const [error, setError] = useState<string | null>(null)
  const [comment, setComment] = useState('')
  const [effect, setEffect] = useState('')
  const [artifactUrl, setArtifactUrl] = useState('')
  const [transferDept, setTransferDept] = useState('')
  const [transferReason, setTransferReason] = useState('')
  const [subTitle, setSubTitle] = useState('')
  const [subPurpose, setSubPurpose] = useState('')
  const [subDone, setSubDone] = useState('Выполнено')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    setStack(taskId ? [taskId] : [])
  }, [taskId])

  async function reload() {
    if (!currentId) return
    const [t, tl, cm, kids] = await Promise.all([
      api<TaskDto>(`/api/tasks/${currentId}`),
      api<TimelineItem[]>(`/api/tasks/${currentId}/timeline`),
      api<CommentDto[]>(`/api/tasks/${currentId}/comments`),
      api<TaskDto[]>(`/api/tasks/${currentId}/subtasks`),
    ])
    setTask(t)
    setTimeline(tl)
    setComments(cm)
    setSubtasks(kids)
  }

  useEffect(() => {
    if (!currentId) {
      setTask(null)
      setSubtasks([])
      return
    }
    setError(null)
    void reload().catch((e: Error) => setError(e.message))
  }, [currentId])

  if (!taskId) return null

  async function run(action: () => Promise<void>) {
    setBusy(true)
    setError(null)
    try {
      await action()
      await reload()
      onChanged?.()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  const hasArtifact =
    !!artifactUrl.trim() ||
    !!task?.artifacts.some((a) => a.storageState !== 'Deleted' && (a.kind === 'Url' || a.kind === 'File'))

  const mutate = task ? allowMutate(task, mode) : false
  const transfer = task ? allowTransfer(task, mode) : false
  const subtask = task ? allowSubtask(task, mode) : false
  const uploadArtifact = task ? allowArtifactUpload(task, mode) : false
  const canComment = task?.canComment ?? false

  return (
    <div className="drawer-backdrop" onClick={onClose}>
      <aside className="drawer" onClick={(e) => e.stopPropagation()}>
        <div className="drawer-head">
          <h2>Карточка задачи</h2>
          <div className="actions">
            {stack.length > 1 && (
              <button type="button" className="ghost" onClick={() => setStack((s) => s.slice(0, -1))}>
                ← К родителю
              </button>
            )}
            <button type="button" className="ghost" onClick={onClose}>
              Закрыть
            </button>
          </div>
        </div>

        {error && <p className="error">{error}</p>}
        {!task && !error && <p className="muted">Загрузка…</p>}

        {task && (
          <>
            <h3>{task.title}</h3>
            <p className="muted">
              {task.departmentCode} · {taskStatusLabel(task.status)} · {task.priority} · уровень {task.depth}
              {task.projectId ? ' · проектная' : ''}
              {task.descendantDonePercent != null ? ` · потомки ${task.descendantDonePercent}% готово` : ''}
              {task.completedOvertime ? ' · Выполнено сверхурочно' : ''}
            </p>
            {task.parentTaskId && (
              <p className="muted">
                Подзадача ·{' '}
                <button
                  type="button"
                  className="linkish"
                  onClick={() =>
                    setStack((s) => {
                      const parent = task.parentTaskId!
                      const idx = s.indexOf(parent)
                      return idx >= 0 ? s.slice(0, idx + 1) : [...s, parent]
                    })
                  }
                >
                  открыть родителя
                </button>
              </p>
            )}
            <dl className="meta-grid">
              <div>
                <dt>Цель</dt>
                <dd>{task.purpose}</dd>
              </div>
              <div>
                <dt>Критерий готовности</dt>
                <dd>{task.doneCriteria}</dd>
              </div>
              <div>
                <dt>Исполнитель</dt>
                <dd>{task.assigneeLogin ?? '—'}</dd>
              </div>
            </dl>

            <section className="block">
              <h4>Подзадачи</h4>
              <ul className="plain-list tree-list">
                {subtasks.map((s) => (
                  <li key={s.id} style={{ paddingLeft: `${Math.min(s.depth, 5) * 0.6}rem` }}>
                    <button type="button" className="linkish" onClick={() => setStack((st) => [...st, s.id])}>
                      {s.title}
                    </button>
                    <span className="muted"> · {taskStatusLabel(s.status)}</span>
                  </li>
                ))}
                {subtasks.length === 0 && <li className="muted">Нет подзадач</li>}
              </ul>
              {subtask && (
                <div className="inline-form">
                  <input placeholder="Название подзадачи" value={subTitle} onChange={(e) => setSubTitle(e.target.value)} />
                  <input placeholder="Цель" value={subPurpose} onChange={(e) => setSubPurpose(e.target.value)} />
                  <input placeholder="Критерий готовности" value={subDone} onChange={(e) => setSubDone(e.target.value)} />
                  <button
                    type="button"
                    disabled={busy || !subTitle.trim() || !subPurpose.trim() || !subDone.trim()}
                    onClick={() =>
                      void run(async () => {
                        const created = await api<TaskDto>(`/api/tasks/${task.id}/subtasks`, {
                          method: 'POST',
                          body: JSON.stringify({
                            title: subTitle,
                            purpose: subPurpose,
                            doneCriteria: subDone,
                          }),
                        })
                        setSubTitle('')
                        setSubPurpose('')
                        setSubDone('Выполнено')
                        setStack((st) => [...st, created.id])
                      })
                    }
                  >
                    Добавить подзадачу
                  </button>
                </div>
              )}
            </section>

            <section className="block">
              <h4>Приложение</h4>
              <ul className="plain-list">
                {task.artifacts
                  .filter((a) => a.storageState !== 'Deleted')
                  .map((a) => (
                    <li key={a.id}>
                      {a.kind === 'File' ? (
                        <button
                          type="button"
                          className="linkish"
                          disabled={busy}
                          onClick={() =>
                            void run(async () => {
                              await downloadArtifact(a.id, a.fileName ?? 'file')
                            })
                          }
                        >
                          {a.fileName ?? 'файл'}
                          {a.sizeBytes != null ? ` (${Math.round(a.sizeBytes / 1024)} КБ)` : ''}
                          {a.storageState === 'Archived' ? ' [архив]' : ''}
                        </button>
                      ) : (
                        <a href={a.url ?? '#'} target="_blank" rel="noreferrer">
                          {a.url}
                        </a>
                      )}
                    </li>
                  ))}
                {task.artifacts.filter((a) => a.storageState !== 'Deleted').length === 0 && (
                  <li className="muted">Пока нет</li>
                )}
              </ul>
              {uploadArtifact && (
                <div className="inline-form">
                  <input
                    type="file"
                    disabled={busy}
                    onChange={(e) => {
                      const file = e.target.files?.[0]
                      e.target.value = ''
                      if (!file) return
                      if (file.size > MAX_UPLOAD_MB * 1024 * 1024) {
                        setError(
                          `Файл больше ${MAX_UPLOAD_MB} МБ. Приложите ссылку (URL) вместо файла.`,
                        )
                        return
                      }
                      void run(async () => {
                        await uploadFile(`/api/tasks/${task.id}/artifacts/upload`, file)
                      })
                    }}
                  />
                  <span className="muted">до {MAX_UPLOAD_MB} МБ; больше — только URL</span>
                </div>
              )}
            </section>

            {mutate && (
              <section className="block">
                <h4>Действия</h4>
                <div className="actions">
                  {task.canClose && (
                    <>
                      <button
                        type="button"
                        disabled={busy}
                        onClick={() =>
                          void run(async () => {
                            await api(`/api/tasks/${task.id}/transition`, {
                              method: 'POST',
                              body: JSON.stringify({ toStatus: 'Review' }),
                            })
                          })
                        }
                      >
                        На проверку
                      </button>
                      <div className="inline-form">
                        <input
                          placeholder="Эффект"
                          value={effect}
                          onChange={(e) => setEffect(e.target.value)}
                        />
                        <input
                          placeholder="URL приложения (если нет файла)"
                          value={artifactUrl}
                          onChange={(e) => setArtifactUrl(e.target.value)}
                        />
                        <button
                          type="button"
                          className="primary"
                          disabled={busy || !effect || !hasArtifact}
                          onClick={() =>
                            void run(async () => {
                              await api(`/api/tasks/${task.id}/close`, {
                                method: 'POST',
                                body: JSON.stringify({
                                  effectSummary: effect,
                                  artifactUrl: artifactUrl.trim() || null,
                                }),
                              })
                            })
                          }
                        >
                          Готово
                        </button>
                      </div>
                    </>
                  )}
                </div>
              </section>
            )}

            {transfer && (
              <section className="block">
                <h4>Перенаправление</h4>
                <div className="inline-form">
                  <select value={transferDept} onChange={(e) => setTransferDept(e.target.value)}>
                    <option value="">Целевой отдел</option>
                    {departments
                      .filter((d) => d.id !== task.departmentId)
                      .map((d) => (
                        <option key={d.id} value={d.id}>
                          {d.code}
                        </option>
                      ))}
                  </select>
                  <input
                    placeholder="Причина"
                    value={transferReason}
                    onChange={(e) => setTransferReason(e.target.value)}
                  />
                  <button
                    type="button"
                    disabled={busy || !transferDept || !transferReason}
                    onClick={() =>
                      void run(async () => {
                        await api(`/api/tasks/${task.id}/transfer`, {
                          method: 'POST',
                          body: JSON.stringify({ toDepartmentId: transferDept, reason: transferReason }),
                        })
                      })
                    }
                  >
                    Запросить
                  </button>
                </div>
              </section>
            )}

            <section className="block">
              <h4>Комментарии</h4>
              <ul className="plain-list">
                {comments.map((c) => (
                  <li key={c.id}>
                    <strong>{c.authorLogin}</strong>: {c.body}
                  </li>
                ))}
              </ul>
              {canComment && (
                <div className="inline-form">
                  <input value={comment} onChange={(e) => setComment(e.target.value)} placeholder="Комментарий" />
                  <button
                    type="button"
                    disabled={busy || !comment.trim()}
                    onClick={() =>
                      void run(async () => {
                        await api(`/api/tasks/${task.id}/comments`, {
                          method: 'POST',
                          body: JSON.stringify({ body: comment }),
                        })
                        setComment('')
                      })
                    }
                  >
                    Отправить
                  </button>
                </div>
              )}
            </section>

            <section className="block">
              <h4>Ветка истории</h4>
              <ul className="timeline">
                {timeline.map((i, idx) => (
                  <li key={`${i.occurredAt}-${idx}`}>
                    <time>{new Date(i.occurredAt).toLocaleString('ru-RU')}</time>
                    <div>
                      <strong>{eventTypeLabel(i.type)}</strong> — {i.summary}
                      {i.actorLogin ? ` (${i.actorLogin})` : ''}
                    </div>
                  </li>
                ))}
              </ul>
            </section>

            {MODE_LABELS[mode] && <p className="muted">{MODE_LABELS[mode]}</p>}
          </>
        )}
      </aside>
    </div>
  )
}
