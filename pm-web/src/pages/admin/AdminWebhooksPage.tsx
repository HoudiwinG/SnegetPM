import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'

type Webhook = {
  id: string
  url: string
  events: string[]
  isActive: boolean
}

export function AdminWebhooksPage() {
  const [items, setItems] = useState<Webhook[]>([])
  const [url, setUrl] = useState('')
  const [secret, setSecret] = useState('')
  const [events, setEvents] = useState('Done,Review')
  const [error, setError] = useState<string | null>(null)

  const load = useCallback(async () => {
    setItems(await api<Webhook[]>('/api/admin/webhooks'))
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  async function create() {
    if (!url.trim()) return
    try {
      await api('/api/admin/webhooks', {
        method: 'POST',
        body: JSON.stringify({
          url: url.trim(),
          secret: secret || null,
          events: events.split(',').map((e) => e.trim()).filter(Boolean),
          isActive: true,
        }),
      })
      setUrl('')
      setSecret('')
      await load()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    }
  }

  return (
    <section className="content pad">
      <h1>Webhooks</h1>
      <p className="lead">Исходящие события (Done, Review и др.) для BI / мессенджеров</p>
      {error && <p className="error">{error}</p>}
      <div className="inline-form">
        <input placeholder="https://…" value={url} onChange={(e) => setUrl(e.target.value)} />
        <input placeholder="Secret (опц.)" value={secret} onChange={(e) => setSecret(e.target.value)} />
        <input placeholder="События через запятую" value={events} onChange={(e) => setEvents(e.target.value)} />
        <button type="button" className="primary" onClick={() => void create()}>
          Добавить
        </button>
      </div>
      <ul className="plain-list" style={{ marginTop: '1rem' }}>
        {items.map((w) => (
          <li key={w.id}>
            <strong>{w.url}</strong> · {w.events.join(', ')} · {w.isActive ? 'активен' : 'выкл'}
          </li>
        ))}
        {items.length === 0 && <li className="muted">Подписок нет</li>}
      </ul>
    </section>
  )
}
