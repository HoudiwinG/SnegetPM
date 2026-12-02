import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, getToken, setToken } from '../api/client'
import type { CurrentUser, DeptRef, LoginResponse, RoleScope } from '../api/types'

const DEPT_KEY = 'sneget_pms_dept'
const ADMIN_TOKEN_KEY = 'sneget_pms_admin_token'
const IMPERSONATING_KEY = 'sneget_pms_impersonating'

type AuthState = {
  user: CurrentUser | null
  loading: boolean
  departments: DeptRef[]
  activeDepartmentId: string | null
  login: (login: string, password: string) => Promise<void>
  logout: () => void
  setActiveDepartmentId: (id: string) => void
  refreshMe: () => Promise<void>
  beginImpersonation: (userId: string) => Promise<void>
  endImpersonation: () => Promise<void>
  isImpersonating: boolean
  isHead: boolean
  isSpecialist: boolean
  isPm: boolean
  isDirector: boolean
  isAdmin: boolean
  headDepartmentIds: string[]
  specialistDepartmentIds: string[]
}

const AuthContext = createContext<AuthState | null>(null)

function scopedIds(roles: RoleScope[], role: string) {
  return roles
    .filter((r) => r.role === role && r.scopeDepartmentId)
    .map((r) => r.scopeDepartmentId!)
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<CurrentUser | null>(null)
  const [departments, setDepartments] = useState<DeptRef[]>([])
  const [activeDepartmentId, setActiveDepartmentIdState] = useState<string | null>(
    () => localStorage.getItem(DEPT_KEY),
  )
  const [loading, setLoading] = useState(true)
  const [isImpersonating, setIsImpersonating] = useState(
    () => !!sessionStorage.getItem(ADMIN_TOKEN_KEY),
  )

  const applyDepartments = useCallback((list: DeptRef[], preferred?: string | null) => {
    setDepartments(list)
    const saved = preferred ?? localStorage.getItem(DEPT_KEY)
    const next = list.find((d) => d.id === saved)?.id ?? list[0]?.id ?? null
    setActiveDepartmentIdState(next)
    if (next) localStorage.setItem(DEPT_KEY, next)
  }, [])

  const refreshMe = useCallback(async () => {
    if (!getToken()) {
      setUser(null)
      setDepartments([])
      return
    }
    const me = await api<CurrentUser>('/api/me')
    setUser(me)
    const deps = await api<DeptRef[]>('/api/me/departments')
    applyDepartments(deps)
    setIsImpersonating(!!sessionStorage.getItem(ADMIN_TOKEN_KEY))
  }, [applyDepartments])

  useEffect(() => {
    refreshMe()
      .catch(() => {
        setToken(null)
        setUser(null)
      })
      .finally(() => setLoading(false))
  }, [refreshMe])

  const login = useCallback(
    async (loginName: string, password: string) => {
      sessionStorage.removeItem(ADMIN_TOKEN_KEY)
      sessionStorage.removeItem(IMPERSONATING_KEY)
      setIsImpersonating(false)
      const res = await api<LoginResponse>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ login: loginName, password }),
      })
      setToken(res.accessToken)
      setUser(res.user)
      const deps = await api<DeptRef[]>('/api/me/departments')
      applyDepartments(deps)
    },
    [applyDepartments],
  )

  const logout = useCallback(() => {
    sessionStorage.removeItem(ADMIN_TOKEN_KEY)
    sessionStorage.removeItem(IMPERSONATING_KEY)
    setIsImpersonating(false)
    setToken(null)
    setUser(null)
    setDepartments([])
    setActiveDepartmentIdState(null)
    localStorage.removeItem(DEPT_KEY)
  }, [])

  const beginImpersonation = useCallback(async (userId: string) => {
    const adminToken = getToken()
    if (!adminToken) throw new Error('Нет токена администратора')
    const res = await api<LoginResponse>(`/api/admin/users/${userId}/impersonate`, { method: 'POST' })
    sessionStorage.setItem(ADMIN_TOKEN_KEY, adminToken)
    sessionStorage.setItem(IMPERSONATING_KEY, res.user.login)
    setToken(res.accessToken)
    setUser(res.user)
    setIsImpersonating(true)
    const deps = await api<DeptRef[]>('/api/me/departments')
    applyDepartments(deps)
  }, [applyDepartments])

  const endImpersonation = useCallback(async () => {
    const adminToken = sessionStorage.getItem(ADMIN_TOKEN_KEY)
    if (!adminToken) {
      setIsImpersonating(false)
      return
    }
    sessionStorage.removeItem(ADMIN_TOKEN_KEY)
    sessionStorage.removeItem(IMPERSONATING_KEY)
    setToken(adminToken)
    setIsImpersonating(false)
    await refreshMe()
    window.location.href = '/admin/users'
  }, [refreshMe])

  const setActiveDepartmentId = useCallback((id: string) => {
    setActiveDepartmentIdState(id)
    localStorage.setItem(DEPT_KEY, id)
  }, [])

  const headDepartmentIds = useMemo(
    () => (user ? scopedIds(user.roles, 'DepartmentHead') : []),
    [user],
  )
  const specialistDepartmentIds = useMemo(
    () => (user ? scopedIds(user.roles, 'Specialist') : []),
    [user],
  )

  const isAdmin =
    !!user?.roles.some((r) => r.role === 'Admin') || !!user?.permissions?.includes('AccessAdminUi')
  const isPm =
    !!user?.roles.some((r) => r.role === 'ProjectManager') ||
    !!user?.permissions?.includes('ManageProjects')
  const isDirector =
    !!user?.roles.some((r) => r.role === 'Director') ||
    !!user?.permissions?.includes('ViewOrgReports')

  const value: AuthState = {
    user,
    loading,
    departments,
    activeDepartmentId,
    login,
    logout,
    setActiveDepartmentId,
    refreshMe,
    beginImpersonation,
    endImpersonation,
    isImpersonating,
    isHead: headDepartmentIds.length > 0,
    isSpecialist: specialistDepartmentIds.length > 0,
    isPm,
    isDirector,
    isAdmin,
    headDepartmentIds,
    specialistDepartmentIds,
  }

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth outside provider')
  return ctx
}
