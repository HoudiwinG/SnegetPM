import { useState } from 'react'
import { AppShell } from '../../components/AppShell'
import { useAuth } from '../../auth/AuthContext'
import { CreateRequestModal } from './CreateRequestModal'

export function SpecialistLayout() {
  const { departments } = useAuth()
  const [showCreate, setShowCreate] = useState(false)

  return (
    <>
      <AppShell
        mode="specialist"
        links={[
          { to: '/specialist', label: 'Мой день' },
          { to: '/specialist/queue', label: 'Очередь отдела' },
          { to: '/specialist/requests', label: 'Мои заявки' },
        ]}
        createLabel="Создать заявку в отдел"
        onCreate={() => setShowCreate(true)}
      />
      {showCreate && <CreateRequestModal departments={departments} onClose={() => setShowCreate(false)} />}
    </>
  )
}
