import { taskSourceLabel, taskStatusLabel, workTypeLabel } from '../i18n/labels'

export type TaskCardModel = {
  id: string
  title: string
  status: string
  priority: string
  source?: string | null
  workType?: string | null
  assignee?: string | null
  assigneeDisplayName?: string | null
  departmentCode?: string | null
  parentTaskId?: string | null
  dueAt?: string | null
  hasArtifacts?: boolean
  hasComments?: boolean
}

type Props = {
  task: TaskCardModel
  onClick?: () => void
  selected?: boolean
  footer?: React.ReactNode
  compact?: boolean
  variant?: 'default' | 'board'
}

function shortId(id: string): string {
  return `T-${id.replace(/-/g, '').slice(0, 6).toUpperCase()}`
}

function initials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  if (parts.length === 0) return '?'
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase()
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
}

function avatarHue(name: string): string {
  let h = 0
  for (let i = 0; i < name.length; i++) h = (h + name.charCodeAt(i) * 17) % 360
  return `hsl(${h} 42% 48%)`
}

function priorityAccent(priority: string): string {
  switch (priority) {
    case 'P1':
      return 'accent-p1'
    case 'P2':
      return 'accent-p2'
    case 'P3':
      return 'accent-p3'
    default:
      return 'accent-p4'
  }
}

function formatDue(iso?: string | null): string | null {
  if (!iso) return null
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return null
  return d.toLocaleDateString('ru-RU', { day: 'numeric', month: 'short' })
}

export function TaskCard({ task, onClick, selected, footer, compact, variant = 'default' }: Props) {
  const who = task.assigneeDisplayName || task.assignee
  const due = formatDue(task.dueAt)
  const meta = [task.departmentCode, taskStatusLabel(task.status)].filter(Boolean).join(' › ')
  const isBoard = variant === 'board'

  const tags: { label: string; tone: string }[] = []
  if (task.priority) tags.push({ label: task.priority, tone: `tag-${task.priority.toLowerCase()}` })
  if (task.workType) tags.push({ label: workTypeLabel(task.workType), tone: 'tag-type' })
  if (task.source) tags.push({ label: taskSourceLabel(task.source), tone: 'tag-source' })

  const body = isBoard ? (
    <>
      <div className="tc-board-top">
        <div className="tc-title">
          {task.parentTaskId ? '↳ ' : ''}
          {task.title}
        </div>
        <div className="tc-board-actions" aria-hidden>
          {task.hasComments ? <span title="Комментарии">💬</span> : null}
          {task.hasArtifacts ? <span title="Вложения">📎</span> : null}
        </div>
      </div>

      <dl className="tc-fields">
        <div>
          <dt>Отдел</dt>
          <dd>{task.departmentCode || '—'}</dd>
        </div>
        <div>
          <dt>Статус</dt>
          <dd>{taskStatusLabel(task.status)}</dd>
        </div>
        <div>
          <dt>Приоритет</dt>
          <dd>{task.priority || '—'}</dd>
        </div>
        <div>
          <dt>Тип</dt>
          <dd>{task.workType ? workTypeLabel(task.workType) : '—'}</dd>
        </div>
        {task.source ? (
          <div>
            <dt>Источник</dt>
            <dd>{taskSourceLabel(task.source)}</dd>
          </div>
        ) : null}
      </dl>

      <div className="tc-footer">
        <div className="tc-people">
          {who ? (
            <>
              <span className="tc-avatar" style={{ background: avatarHue(who) }} aria-hidden>
                {initials(who)}
              </span>
              <span className="tc-name">{who}</span>
            </>
          ) : (
            <span className="tc-name muted">Без исполнителя</span>
          )}
        </div>
        <div className="tc-icons">
          {due ? (
            <span className="tc-icon" title="Срок">
              {due}
            </span>
          ) : (
            <span className="tc-icon muted">{shortId(task.id)}</span>
          )}
        </div>
      </div>
      {footer}
    </>
  ) : (
    <>
      <div className="tc-top">
        <span className="tc-id">{shortId(task.id)}</span>
        {task.parentTaskId ? <span className="tc-badge">подзадача</span> : null}
      </div>
      {meta ? <div className="tc-meta">{meta}</div> : null}
      <div className="tc-title">
        {task.parentTaskId ? '↳ ' : ''}
        {task.title}
      </div>
      {!compact && tags.length > 0 && (
        <div className="tc-tags">
          {tags.map((t) => (
            <span key={t.label + t.tone} className={`tc-tag ${t.tone}`}>
              {t.label}
            </span>
          ))}
        </div>
      )}
      <div className="tc-footer">
        <div className="tc-people">
          {who ? (
            <>
              <span className="tc-avatar" style={{ background: avatarHue(who) }} aria-hidden>
                {initials(who)}
              </span>
              <span className="tc-name">{who}</span>
            </>
          ) : (
            <span className="tc-name muted">Без исполнителя</span>
          )}
        </div>
        <div className="tc-icons">
          {due && (
            <span className="tc-icon" title="Срок">
              📅 {due}
            </span>
          )}
          {task.hasArtifacts && (
            <span className="tc-icon" title="Вложения">
              📎
            </span>
          )}
          {task.hasComments && (
            <span className="tc-icon" title="Комментарии">
              💬
            </span>
          )}
        </div>
      </div>
      {footer}
    </>
  )

  const className = [
    'task-chip',
    isBoard ? 'task-chip-board' : priorityAccent(task.priority),
    selected ? 'selected' : '',
  ]
    .filter(Boolean)
    .join(' ')

  if (onClick) {
    return (
      <button type="button" className={className} onClick={onClick}>
        {body}
      </button>
    )
  }

  return <article className={className}>{body}</article>
}
