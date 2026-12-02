import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'

type SearchHit = {
  kind: string
  id: string
  title: string
  subtitle?: string | null
  projectId?: string | null
  departmentId?: string | null
  status?: string | null
}

export function GlobalSearch() {
  const { user } = useAuth()
  const [q, setQ] = useState('')
  const [open, setOpen] = useState(false)
  const [hits, setHits] = useState<SearchHit[]>([])
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const search = useCallback(async (query: string) => {
    if (query.trim().length < 2) {
      setHits([])
      return
    }
    setBusy(true)
    setError(null)
    try {
      const data = await api<{ query: string; hits: SearchHit[] }>(
        `/api/search?q=${encodeURIComponent(query.trim())}&limit=20`,
      )
      setHits(data.hits)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка поиска')
      setHits([])
    } finally {
      setBusy(false)
    }
  }, [])

  useEffect(() => {
    if (!open) return
    const t = setTimeout(() => void search(q), 250)
    return () => clearTimeout(t)
  }, [q, open, search])

  if (!user) return null

  function onSubmit(e: FormEvent) {
    e.preventDefault()
    setOpen(true)
    void search(q)
  }

  function hrefFor(hit: SearchHit): string {
    if (hit.kind === 'project') return `/pm/plan?project=${hit.id}`
    if (hit.projectId) return `/pm/plan?project=${hit.projectId}`
    return '/specialist'
  }

  return (
    <div className="global-search">
      <form onSubmit={onSubmit}>
        <input
          type="search"
          placeholder="Поиск задач и проектов…"
          value={q}
          onChange={(e) => {
            setQ(e.target.value)
            setOpen(true)
          }}
          onFocus={() => setOpen(true)}
          aria-label="Глобальный поиск"
        />
      </form>
      {open && (q.trim().length >= 2 || hits.length > 0 || error) && (
        <div className="global-search-panel">
          <button type="button" className="ghost global-search-close" onClick={() => setOpen(false)}>
            Закрыть
          </button>
          {busy && <p className="muted">Поиск…</p>}
          {error && <p className="error">{error}</p>}
          {!busy && !error && hits.length === 0 && q.trim().length >= 2 && (
            <p className="muted">Ничего не найдено</p>
          )}
          <ul className="plain-list">
            {hits.map((h) => (
              <li key={`${h.kind}-${h.id}`}>
                <Link to={hrefFor(h)} onClick={() => setOpen(false)}>
                  <strong>{h.kind === 'project' ? 'Проект' : 'Задача'}</strong>: {h.title}
                </Link>
                {h.subtitle && <div className="muted">{h.subtitle}</div>}
                {h.status && <div className="muted">{h.status}</div>}
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  )
}
