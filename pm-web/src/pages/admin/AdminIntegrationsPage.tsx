import { useCallback, useEffect, useState } from 'react'
import { api } from '../../api/client'

type LdapSettings = {
  enabled: boolean
  connectionString: string
  host: string
  port: number
  useSsl: boolean
  searchBase: string
  bindUser: string
  bindPasswordSet: boolean
  usernameAttribute: string
  autoProvision: boolean
}

type SmtpSettings = {
  enabled: boolean
  connectionString: string
  host: string
  port: number
  useSsl: boolean
  userName?: string | null
  passwordSet: boolean
  fromAddress: string
  fromDisplayName: string
}

export function AdminIntegrationsPage() {
  const [ldap, setLdap] = useState<LdapSettings | null>(null)
  const [smtp, setSmtp] = useState<SmtpSettings | null>(null)
  const [ldapBindPassword, setLdapBindPassword] = useState('')
  const [smtpPassword, setSmtpPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [info, setInfo] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const load = useCallback(async () => {
    const [l, s] = await Promise.all([
      api<LdapSettings>('/api/admin/integrations/ldap'),
      api<SmtpSettings>('/api/admin/integrations/smtp'),
    ])
    setLdap(l)
    setSmtp(s)
    setLdapBindPassword('')
    setSmtpPassword('')
  }, [])

  useEffect(() => {
    void load().catch((e: Error) => setError(e.message))
  }, [load])

  async function saveLdap() {
    if (!ldap) return
    setBusy(true)
    setError(null)
    setInfo(null)
    try {
      const saved = await api<LdapSettings>('/api/admin/integrations/ldap', {
        method: 'PUT',
        body: JSON.stringify({
          enabled: ldap.enabled,
          connectionString: ldap.connectionString || null,
          host: ldap.host,
          port: ldap.port,
          useSsl: ldap.useSsl,
          searchBase: ldap.searchBase,
          bindUser: ldap.bindUser,
          bindPassword: ldapBindPassword.length > 0 ? ldapBindPassword : null,
          usernameAttribute: ldap.usernameAttribute,
          autoProvision: ldap.autoProvision,
        }),
      })
      setLdap(saved)
      setLdapBindPassword('')
      setInfo('Настройки LDAP сохранены')
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  async function saveSmtp() {
    if (!smtp) return
    setBusy(true)
    setError(null)
    setInfo(null)
    try {
      const saved = await api<SmtpSettings>('/api/admin/integrations/smtp', {
        method: 'PUT',
        body: JSON.stringify({
          enabled: smtp.enabled,
          connectionString: smtp.connectionString || null,
          host: smtp.host,
          port: smtp.port,
          useSsl: smtp.useSsl,
          userName: smtp.userName,
          password: smtpPassword.length > 0 ? smtpPassword : null,
          fromAddress: smtp.fromAddress,
          fromDisplayName: smtp.fromDisplayName,
        }),
      })
      setSmtp(saved)
      setSmtpPassword('')
      setInfo('Настройки SMTP сохранены')
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ошибка')
    } finally {
      setBusy(false)
    }
  }

  if (!ldap || !smtp) {
    return (
      <section>
        <h1>Интеграции</h1>
        {error ? <p className="error">{error}</p> : <p className="muted">Загрузка…</p>}
      </section>
    )
  }

  return (
    <section>
      <h1>Интеграции</h1>
      <p className="lead">LDAP (каталог пользователей) и SMTP (почта уведомлений)</p>
      {error && <p className="error">{error}</p>}
      {info && <p className="muted">{info}</p>}

      <div className="panel">
        <h2>LDAP</h2>
        <label className="muted">
          <input
            type="checkbox"
            checked={ldap.enabled}
            onChange={(e) => setLdap({ ...ldap, enabled: e.target.checked })}
          />{' '}
          Включить LDAP
        </label>
        <div className="stack" style={{ marginTop: '0.75rem' }}>
          <label>
            Строка подключения
            <input
              placeholder="ldap://dc.example.local:389 или ldaps://dc:636"
              value={ldap.connectionString}
              onChange={(e) => setLdap({ ...ldap, connectionString: e.target.value })}
            />
          </label>
          <div className="inline-form">
            <label>
              Хост
              <input value={ldap.host} onChange={(e) => setLdap({ ...ldap, host: e.target.value })} />
            </label>
            <label>
              Порт
              <input
                type="number"
                value={ldap.port}
                onChange={(e) => setLdap({ ...ldap, port: Number(e.target.value) || 389 })}
              />
            </label>
            <label className="muted">
              <input
                type="checkbox"
                checked={ldap.useSsl}
                onChange={(e) => setLdap({ ...ldap, useSsl: e.target.checked })}
              />{' '}
              SSL
            </label>
          </div>
          <label>
            Search base
            <input
              placeholder="ou=users,dc=example,dc=local"
              value={ldap.searchBase}
              onChange={(e) => setLdap({ ...ldap, searchBase: e.target.value })}
            />
          </label>
          <label>
            Учётная запись службы (bind)
            <input
              placeholder="user или user@domain или DOMAIN\user"
              value={ldap.bindUser}
              onChange={(e) => setLdap({ ...ldap, bindUser: e.target.value })}
              autoComplete="off"
            />
          </label>
          <label>
            Пароль учётной записи LDAP
            <input
              type="password"
              placeholder={ldap.bindPasswordSet ? '•••••••• (оставьте пустым, чтобы не менять)' : 'Пароль'}
              value={ldapBindPassword}
              onChange={(e) => setLdapBindPassword(e.target.value)}
              autoComplete="new-password"
            />
          </label>
          <label>
            Атрибут логина
            <input
              value={ldap.usernameAttribute}
              onChange={(e) => setLdap({ ...ldap, usernameAttribute: e.target.value })}
            />
          </label>
          <label className="muted">
            <input
              type="checkbox"
              checked={ldap.autoProvision}
              onChange={(e) => setLdap({ ...ldap, autoProvision: e.target.checked })}
            />{' '}
            Автосоздание пользователя при первом входе через LDAP
          </label>
          <button type="button" className="primary" disabled={busy} onClick={() => void saveLdap()}>
            Сохранить LDAP
          </button>
        </div>
      </div>

      <div className="panel">
        <h2>SMTP</h2>
        <label className="muted">
          <input
            type="checkbox"
            checked={smtp.enabled}
            onChange={(e) => setSmtp({ ...smtp, enabled: e.target.checked })}
          />{' '}
          Включить отправку почты
        </label>
        <div className="stack" style={{ marginTop: '0.75rem' }}>
          <label>
            Строка подключения
            <input
              placeholder="smtp://mail.example.ru:25 или smtps://mail:465"
              value={smtp.connectionString}
              onChange={(e) => setSmtp({ ...smtp, connectionString: e.target.value })}
            />
          </label>
          <div className="inline-form">
            <label>
              Хост
              <input value={smtp.host} onChange={(e) => setSmtp({ ...smtp, host: e.target.value })} />
            </label>
            <label>
              Порт
              <input
                type="number"
                value={smtp.port}
                onChange={(e) => setSmtp({ ...smtp, port: Number(e.target.value) || 25 })}
              />
            </label>
            <label className="muted">
              <input
                type="checkbox"
                checked={smtp.useSsl}
                onChange={(e) => setSmtp({ ...smtp, useSsl: e.target.checked })}
              />{' '}
              SSL
            </label>
          </div>
          <label>
            Логин SMTP
            <input
              value={smtp.userName ?? ''}
              onChange={(e) => setSmtp({ ...smtp, userName: e.target.value })}
              autoComplete="off"
            />
          </label>
          <label>
            Пароль SMTP
            <input
              type="password"
              placeholder={smtp.passwordSet ? '•••••••• (оставьте пустым, чтобы не менять)' : 'Пароль'}
              value={smtpPassword}
              onChange={(e) => setSmtpPassword(e.target.value)}
              autoComplete="new-password"
            />
          </label>
          <label>
            From (адрес)
            <input
              value={smtp.fromAddress}
              onChange={(e) => setSmtp({ ...smtp, fromAddress: e.target.value })}
            />
          </label>
          <label>
            From (имя)
            <input
              value={smtp.fromDisplayName}
              onChange={(e) => setSmtp({ ...smtp, fromDisplayName: e.target.value })}
            />
          </label>
          <button type="button" className="primary" disabled={busy} onClick={() => void saveSmtp()}>
            Сохранить SMTP
          </button>
        </div>
      </div>
    </section>
  )
}
