import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'

/** Упрощённый мобильный экран: быстрые ссылки на claim/review контуры. */
export function MobileQuickPage() {
  const [standalone, setStandalone] = useState(false)

  useEffect(() => {
    setStandalone(window.matchMedia('(display-mode: standalone)').matches)
  }, [])

  const installHint = useCallback(() => {
    alert('Добавьте приложение на домашний экран через меню браузера (PWA).')
  }, [])

  return (
    <section className="content pad mobile-quick">
      <h1>Быстрый доступ</h1>
      <p className="lead">
        Мобильный режим для цеха: очередь, мой день, проверка. {standalone ? 'PWA запущено.' : 'Можно установить как приложение.'}
      </p>
      {!standalone && (
        <button type="button" onClick={installHint}>
          Как установить PWA
        </button>
      )}
      <ul className="plain-list" style={{ marginTop: '1rem', fontSize: '1.1rem' }}>
        <li>
          <Link to="/specialist">Мой день</Link>
        </li>
        <li>
          <Link to="/specialist/queue">Очередь (claim)</Link>
        </li>
        <li>
          <Link to="/head">Входящие / review</Link>
        </li>
        <li>
          <Link to="/head/board">Доска отдела</Link>
        </li>
      </ul>
    </section>
  )
}
