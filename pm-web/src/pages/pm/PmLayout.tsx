import { useEffect, useState } from 'react'
import { Outlet } from 'react-router-dom'
import { api } from '../../api/client'
import type { DeptRef } from '../../api/types'
import { useAuth } from '../../auth/AuthContext'
import { TopBar } from '../../components/TopBar'
import { CreateRequestModal } from '../specialist/CreateRequestModal'

export function PmLayout() {
  const { user, isPm, isAdmin } = useAuth()
  const isDirector = !!user?.roles.some((r) => r.role === 'Director')
  const [departments, setDepartments] = useState<DeptRef[]>([])
  const [showRequest, setShowRequest] = useState(false)

  useEffect(() => {
    if (!isDirector) return
    void api<DeptRef[]>('/api/departments')
      .then(setDepartments)
      .catch(() => setDepartments([]))
  }, [isDirector])

  return (
    <div className="shell">
      <TopBar
        extraActions={
          isDirector ? (
            <button type="button" className="primary" onClick={() => setShowRequest(true)}>
              Создать заявку в отдел
            </button>
          ) : null
        }
      />
      <Outlet context={{ isPm, isAdmin, isDirector }} />
      {showRequest && (
        <CreateRequestModal
          departments={departments}
          onClose={() => setShowRequest(false)}
        />
      )}
    </div>
  )
}
