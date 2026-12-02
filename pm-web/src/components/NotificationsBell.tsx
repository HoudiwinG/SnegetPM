import { useCallback, useEffect, useState } from 'react'
import { api } from '../api/client'
import type { NotificationDto } from '../api/types'

function sourceLabel(kind?: string | null): string {
  switch (kind) {
    case 'Comment':
      return 'Комментарий'
    case 'Assignment':
      return 'Назначение'
    case 'Rejection':
      return 'Отклонение'
    case 'Transfer':
      return 'Перенаправление'
    case 'Project':
      return 'Проект'
    default:
      return 'Система'
  }
}

function formatWhen(iso: string): string {
  const d = new Date(iso)
  if (Number.isNaN(d.getTime())) return iso
  return d.toLocaleString('ru-RU', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

function BellIcon() {
  return (
    <svg className="bell-icon" viewBox="0 0 24 24" width="20" height="20" aria-hidden="true">
      <path
        fill="currentColor"
        d="M12 22a2.5 2.5 0 0 0 2.45-2h-4.9A2.5 2.5 0 0 0 12 22Zm8-3H4v-1.5l1.5-1.5V11a6.5 6.5 0 0 1 5-6.32V4a1.5 1.5 0 1 1 3 0v.68A6.5 6.5 0 0 1 18.5 11v4.5L20 19V19Z"
      />
    </svg>
  )
}

export function NotificationsBell() {
  const [open, setOpen] = useState(false)
  const [items, setItems] = useState<NotificationDto[]>([])

  const load = useCallback(async () => {
    try {
      const data = await api<NotificationDto[]>('/api/notifications?unreadOnly=true')
      setItems(data)
    } catch {
      setItems([])
    }
  }, [])

  useEffect(() => {
    void load()
    const t = setInterval(() => void load(), 30000)
    return () => clearInterval(t)
  }, [load])

  async function markRead(id: string) {
    await api(`/api/notifications/${id}/read`, { method: 'POST' })
    setItems((prev) => prev.filter((n) => n.id !== id))
  }

  return (
    <div className="bell-wrap">
      <button
        type="button"
        className="icon-btn bell-btn"
        onClick={() => {
          setOpen((v) => !v)
          void load()
        }}
        aria-label="Уведомления"
      >
        <BellIcon />
        {items.length > 0 && <span className="badge">{items.length}</span>}
      </button>
      {open && (
        <div className="bell-panel">
          <div className="bell-head">Уведомления</div>
          {items.length === 0 && <p className="muted pad">Нет непрочитанных</p>}
          <ul>
            {items.map((n) => {
              const who = n.actorDisplayName || n.actorLogin
              return (
                <li key={n.id}>
                  <div className="bell-meta">
                    <time dateTime={n.createdAt}>{formatWhen(n.createdAt)}</time>
                    <span className="bell-source">
                      {sourceLabel(n.sourceKind)}
                      {who ? ` · ${who}` : ''}
                    </span>
                  </div>
                  <strong>{n.title}</strong>
                  <p>{n.body}</p>
                  <button type="button" className="linkish" onClick={() => void markRead(n.id)}>
                    Прочитано
                  </button>
                </li>
              )
            })}
          </ul>
        </div>
      )}
    </div>
  )
}
