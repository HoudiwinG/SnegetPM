import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'
import type { TransferDto } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { transferStatusLabel } from '../../i18n/labels'

export function TransfersPage() {
  const { headDepartmentIds } = useAuth()
  const [items, setItems] = useState<TransferDto[]>([])
  const [error, setError] = useState<string | null>(null)
  const [rejectComments, setRejectComments] = useState<Record<string, string>>({})

  const load = useCallback(async () => {
    const data = await api<TransferDto[]>('/api/transfers/queue')
    setItems(data)
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  async function act(id: string, path: string, body?: object) {
    setError(null)
    try {
      await api(`/api/transfers/${id}/${path}`, {
        method: 'POST',
        body: body ? JSON.stringify(body) : '{}',
      })
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  const asSource = items.filter(
    (t) => t.status === 'PendingSource' && headDepartmentIds.includes(t.fromDepartmentId),
  )
  const asTarget = items.filter(
    (t) => t.status === 'PendingTarget' && headDepartmentIds.includes(t.toDepartmentId),
  )

  function renderList(list: TransferDto[], kind: 'source' | 'target') {
    return list.map((t) => (
      <article key={t.id} className="task-card">
        <div>
          <h3>
            {t.fromDepartmentCode} → {t.toDepartmentCode}
          </h3>
          <p className="muted">
            {transferStatusLabel(t.status)} · инициатор {t.initiatorLogin}
          </p>
          <p>{t.reason}</p>
        </div>
        <div className="stack">
          <button
            type="button"
            className="primary"
            onClick={() => void act(t.id, kind === 'source' ? 'approve-source' : 'approve-target')}
          >
            Одобрить
          </button>
          <div className="inline-form">
            <input
              placeholder="Комментарий отказа"
              value={rejectComments[t.id] ?? ''}
              onChange={(e) => setRejectComments((m) => ({ ...m, [t.id]: e.target.value }))}
            />
            <button
              type="button"
              onClick={() =>
                void act(t.id, kind === 'source' ? 'reject-source' : 'reject-target', {
                  reviewComment: rejectComments[t.id] ?? '',
                })
              }
            >
              Отклонить
            </button>
          </div>
        </div>
      </article>
    ))
  }

  return (
    <section>
      <h1>Перенаправления</h1>
      {error && <p className="error">{error}</p>}
      <h2>Как источник ({asSource.length})</h2>
      <div className="card-list">{asSource.length ? renderList(asSource, 'source') : <p className="muted">Пусто</p>}</div>
      <h2>Как принимающий ({asTarget.length})</h2>
      <div className="card-list">{asTarget.length ? renderList(asTarget, 'target') : <p className="muted">Пусто</p>}</div>
    </section>
  )
}
