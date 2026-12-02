import { AppShell } from '../../components/AppShell'

export function AdminLayout() {
  return (
    <AppShell
      mode="admin"
      links={[
        { to: '/admin', label: 'Задачи' },
        { to: '/admin/users', label: 'Пользователи' },
        { to: '/admin/roles', label: 'Роли' },
        { to: '/admin/departments', label: 'Отделы' },
        { to: '/admin/audit', label: 'Аудит' },
        { to: '/admin/webhooks', label: 'Webhooks' },
        { to: '/admin/integrations', label: 'Интеграции' },
      ]}
    />
  )
}
