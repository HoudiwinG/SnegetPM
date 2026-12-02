import { useCallback, useEffect, useMemo, useState } from 'react'
import { AppShell } from '../../components/AppShell'
import { useAuth } from '../../auth/AuthContext'
import { api } from '../../api/client'
import type { BoardTask } from '../../api/types'
import { CreateTaskModal } from './CreateTaskModal'

export function HeadLayout() {
  const { activeDepartmentId, departments, headDepartmentIds, setActiveDepartmentId } = useAuth()
  const [showCreate, setShowCreate] = useState(false)
  const [inboxCount, setInboxCount] = useState(0)

  const headDeps = useMemo(
    () => departments.filter((d) => headDepartmentIds.includes(d.id)),
    [departments, headDepartmentIds],
  )

  useEffect(() => {
    if (headDeps.length === 0) return
    if (!activeDepartmentId || !headDeps.some((d) => d.id === activeDepartmentId)) {
      setActiveDepartmentId(headDeps[0].id)
    }
  }, [activeDepartmentId, headDeps, setActiveDepartmentId])

  const loadBadge = useCallback(async () => {
    if (!activeDepartmentId || !headDepartmentIds.includes(activeDepartmentId)) return
    try {
      const data = await api<{ tasks: BoardTask[] }>(`/api/departments/${activeDepartmentId}/board`)
      const count = data.tasks.filter(
        (t) => t.source === 'DepartmentRequest' && !t.assigneeId && t.status === 'Backlog',
      ).length
      setInboxCount(count)
    } catch {
      setInboxCount(0)
    }
  }, [activeDepartmentId, headDepartmentIds])

  useEffect(() => {
    void loadBadge()
    const t = setInterval(() => void loadBadge(), 20000)
    return () => clearInterval(t)
  }, [loadBadge])

  useEffect(() => {
    const open = () => setShowCreate(true)
    const changed = () => void loadBadge()
    window.addEventListener('pms:open-create-task', open)
    window.addEventListener('pms:tasks-changed', changed)
    return () => {
      window.removeEventListener('pms:open-create-task', open)
      window.removeEventListener('pms:tasks-changed', changed)
    }
  }, [loadBadge])

  return (
    <>
      <AppShell
        mode="head"
        links={[
          { to: '/head', label: 'Входящие заявки', badge: inboxCount || undefined },
          { to: '/head/board', label: 'Доска отдела' },
          { to: '/head/transfers', label: 'Перенаправления' },
          { to: '/head/team', label: 'Команда' },
          { to: '/head/projects', label: 'Проекты' },
          { to: '/head/report', label: 'Отчёт' },
          { to: '/head/load', label: 'Нагрузка' },
          { to: '/head/sla', label: 'SLA' },
        ]}
        createLabel="Создать задачу"
        onCreate={() => setShowCreate(true)}
      />
      {showCreate && (
        <CreateTaskModal
          departments={headDeps}
          defaultDepartmentId={activeDepartmentId}
          onClose={() => setShowCreate(false)}
          onCreated={() => void loadBadge()}
        />
      )}
    </>
  )
}
